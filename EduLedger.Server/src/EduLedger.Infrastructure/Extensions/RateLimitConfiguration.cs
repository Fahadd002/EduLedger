using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace EduLedger.Infrastructure.Extensions
{
    public static class RateLimitConfiguration
    {
        public const string GlobalPolicy = "api";
        public const string AuthPolicy = "auth";

        private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);
        private const int AuthPermitLimit = 5;
        private const int GlobalPermitLimit = 100;

        // Endpoints that are throttled strictly (credential stuffing / OTP guessing protection).
        private static readonly string[] AuthPathSuffixes =
        {
            "/register",
            "/login",
            "/verify-email",
            "/resend-verification-otp",
            "/forgot-password",
            "/reset-password",
            "/change-password"
        };

        private static readonly ConcurrentDictionary<string, WindowCounter> Counters = new();

        /// <summary>
        /// Adds IP-based fixed-window rate limiting to the pipeline.
        /// <para>
        /// Why this exists: it centralises throttling in one place instead of annotating every
        /// controller action. A fixed-window limiter is cheap and predictable; auth endpoints get a
        /// strict budget (5 per 15 minutes) to slow credential-stuffing and OTP guessing, while all
        /// other requests get a generous guard (100 per 15 minutes).
        /// </para>
        /// <para>
        /// Rejected requests are returned in the same JSON envelope as the rest of the API so the
        /// client always receives a consistent error shape. A small in-memory counter is used so the
        /// extension has no dependency on the ASP.NET Core rate-limiting integration and can live in
        /// the Infrastructure class library.
        /// </para>
        /// </summary>
        public static IApplicationBuilder UseRateLimitConfiguration(this IApplicationBuilder app)
        {
            return app.Use(async (context, next) =>
            {
                var isAuth = IsAuthPath(context.Request.Path);
                var limit = isAuth ? AuthPermitLimit : GlobalPermitLimit;
                var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                var key = (isAuth ? AuthPolicy : GlobalPolicy) + ":" + ip;

                if (!TryIncrement(key, limit))
                {
                    context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsJsonAsync(new
                    {
                        message = "Too many requests, please try again later.",
                        type = "Warning",
                        code = StatusCodes.Status429TooManyRequests
                    });
                    return;
                }

                await next();
            });
        }

        private static bool TryIncrement(string key, int limit)
        {
            var now = DateTimeOffset.UtcNow;
            var counter = Counters.GetOrAdd(key, _ => new WindowCounter(now));
            lock (counter)
            {
                if (now - counter.Start >= Window)
                {
                    counter.Start = now;
                    counter.Count = 0;
                }

                counter.Count++;
                return counter.Count <= limit;
            }
        }

        private static bool IsAuthPath(PathString path)
        {
            var value = path.Value ?? string.Empty;
            return AuthPathSuffixes.Any(suffix =>
                value.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
        }

        private sealed class WindowCounter(DateTimeOffset start)
        {
            public DateTimeOffset Start = start;
            public int Count;
        }
    }
}