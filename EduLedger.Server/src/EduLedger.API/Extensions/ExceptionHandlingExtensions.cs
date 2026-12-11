using EduLedger.Domain.Common.Models;
using EduLedger.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EduLedger.API.Extensions;

public static class ExceptionHandlingExtensions
{
    public static IApplicationBuilder UseApiExceptionHandling(this IApplicationBuilder app)
    {
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;
                var (status, message) = exception switch
                {
                    DuplicateDataException ex => (StatusCodes.Status409Conflict, ex.Message),
                    ConflictException ex => (StatusCodes.Status409Conflict, ex.Message),
                    UnprocessableEntityException ex => (StatusCodes.Status422UnprocessableEntity, ex.Message),
                    NotFoundException ex => (StatusCodes.Status404NotFound, ex.Message),
                    KeyNotFoundException ex => (StatusCodes.Status404NotFound, ex.Message),
                    ArgumentException ex => (StatusCodes.Status400BadRequest, ex.Message),
                    UnauthorizedAccessException => (StatusCodes.Status403Forbidden, "You do not have permission to perform this action."),
                    _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.")
                };

                if (status >= 500)
                {
                    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GlobalException");
                    logger.LogError(exception, "Unhandled exception");
                }

                context.Response.StatusCode = status;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(ApiResponse<object?>.Failure(message, status));
            });
        });

        return app;
    }
}