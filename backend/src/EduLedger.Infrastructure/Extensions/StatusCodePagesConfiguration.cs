using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace EduLedger.Infrastructure.Extensions
{
    public static class StatusCodePagesConfiguration
    {
        /// <summary>
        /// Rewrites framework-generated, bodyless error responses (401/403/404/405 and any other
        /// status) into the standard JSON envelope <c>{ message, type, code }</c>.
        /// <para>
        /// Why this exists: when a request is rejected by the pipeline before it reaches a controller
        /// (for example a missing endpoint, a failed <c>[Authorize]</c> check, or a method mismatch),
        /// ASP.NET Core returns an empty body. The web client's axios layer expects a consistent JSON
        /// shape, so without this it would surface a blank error. This keeps every error response in the
        /// same contract the controllers already use.
        /// </para>
        /// <para>
        /// It deliberately does nothing when the response has already started, already has a body, or is
        /// HTML, so it never corrupts responses produced by controllers, Swagger, or static files.
        /// </para>
        /// </summary>
        public static IApplicationBuilder UseJsonStatusCodePages(this IApplicationBuilder app)
        {
            return app.UseStatusCodePages(async statusCodeContext =>
            {
                var httpContext = statusCodeContext.HttpContext;
                if (httpContext.Response.HasStarted)
                {
                    return;
                }

                if (httpContext.Response.ContentLength is not null ||
                    httpContext.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true)
                {
                    return;
                }

                var message = httpContext.Response.StatusCode switch
                {
                    // 4xx client errors
                    StatusCodes.Status400BadRequest => "The request was invalid or could not be understood.",
                    StatusCodes.Status401Unauthorized => "Authentication is required.",
                    StatusCodes.Status402PaymentRequired => "Payment is required to complete this request.",
                    StatusCodes.Status403Forbidden => "You do not have permission to access this resource.",
                    StatusCodes.Status404NotFound => "The requested resource was not found.",
                    StatusCodes.Status405MethodNotAllowed => "The HTTP method is not allowed for this resource.",
                    StatusCodes.Status406NotAcceptable => "The requested format is not acceptable.",
                    StatusCodes.Status407ProxyAuthenticationRequired => "Proxy authentication is required.",
                    StatusCodes.Status408RequestTimeout => "The request timed out. Please try again.",
                    StatusCodes.Status409Conflict => "The request conflicts with the current state of the resource.",
                    StatusCodes.Status410Gone => "The requested resource is no longer available.",
                    StatusCodes.Status411LengthRequired => "A Content-Length header is required.",
                    StatusCodes.Status412PreconditionFailed => "A request precondition failed.",
                    StatusCodes.Status413PayloadTooLarge => "The request payload is too large.",
                    StatusCodes.Status414UriTooLong => "The request URI is too long.",
                    StatusCodes.Status415UnsupportedMediaType => "The request media type is not supported.",
                    StatusCodes.Status416RangeNotSatisfiable => "The requested range is not satisfiable.",
                    StatusCodes.Status417ExpectationFailed => "The server cannot meet the Expect request header.",
                    StatusCodes.Status418ImATeapot => "I'm a teapot.",
                    StatusCodes.Status421MisdirectedRequest => "The request was directed at a server that cannot respond.",
                    StatusCodes.Status422UnprocessableEntity => "The request was well-formed but could not be processed.",
                    StatusCodes.Status423Locked => "The resource is locked.",
                    StatusCodes.Status424FailedDependency => "The request failed because a dependency failed.",
                    425 => "The request was sent too early. Please try again later.",
                    StatusCodes.Status426UpgradeRequired => "An upgrade to a different protocol is required.",
                    StatusCodes.Status428PreconditionRequired => "A precondition is required for this request.",
                    StatusCodes.Status429TooManyRequests => "Too many requests, please try again later.",
                    StatusCodes.Status431RequestHeaderFieldsTooLarge => "The request headers are too large.",
                    StatusCodes.Status451UnavailableForLegalReasons => "This resource is unavailable for legal reasons.",

                    // 5xx server errors
                    StatusCodes.Status500InternalServerError => "An unexpected error occurred on the server.",
                    StatusCodes.Status501NotImplemented => "The server does not support this functionality.",
                    StatusCodes.Status502BadGateway => "The server received an invalid response from an upstream server.",
                    StatusCodes.Status503ServiceUnavailable => "The service is temporarily unavailable. Please try again later.",
                    StatusCodes.Status504GatewayTimeout => "The upstream server did not respond in time.",
                    505 => "The HTTP version is not supported.",
                    StatusCodes.Status506VariantAlsoNegotiates => "The server configuration is invalid.",
                    StatusCodes.Status507InsufficientStorage => "The server has insufficient storage to complete the request.",
                    StatusCodes.Status508LoopDetected => "A request loop was detected.",
                    StatusCodes.Status510NotExtended => "Further extensions are required to fulfill the request.",
                    StatusCodes.Status511NetworkAuthenticationRequired => "Network authentication is required.",

                    _ => "The request could not be completed."
                };

                httpContext.Response.ContentType = "application/json";
                await httpContext.Response.WriteAsJsonAsync(new
                {
                    message,
                    type = "Danger",
                    responseCode = httpContext.Response.StatusCode,
                    data = (object?)null
                });
            });
        }
    }
}