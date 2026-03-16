using System.Net;
using System.Text.Json;
using RegApi.Models;
using RegApi.Exceptions; 

namespace RegApi.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["TraceId"] = context.TraceIdentifier
        }))
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unhandled exception has occurred: {Message}", ex.Message);
                await HandleExceptionAsync(context, ex);
            }
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        // Default to 500 Internal Server Error
        var statusCode = (int)HttpStatusCode.InternalServerError;
        var errorCode = "SERVER_ERROR";
        var message = "An unexpected error occurred.";

        // MAP KNOWN EXCEPTIONS
        switch (exception)
        {
            case NotFoundException:
                statusCode = (int)HttpStatusCode.NotFound;
                errorCode = "NOT_FOUND";
                message = exception.Message;
                break;

            case BusinessException: // Custom logic errors (e.g., "Inventory empty")
                statusCode = (int)HttpStatusCode.BadRequest;
                errorCode = "BUSINESS_RULE_VIOLATION";
                message = exception.Message;
                break;

            case UnauthorizedAccessException:
                statusCode = (int)HttpStatusCode.Unauthorized;
                errorCode = "UNAUTHORIZED";
                message = "You are not authorized to access this resource.";
                break;

            case ArgumentException: // Validation errors
                statusCode = (int)HttpStatusCode.BadRequest;
                errorCode = "VALIDATION_ERROR";
                message = exception.Message;
                break;
        }

        context.Response.StatusCode = statusCode;

        // Create the response object based on your requirements
        var response = new ApiErrorResponse
        {
            TraceId = context.TraceIdentifier, // Unique ID for this specific request
            ErrorCode = errorCode,
            Message = exception is Exception ? exception.Message : message, // In Dev, you might want exception.Message for everything
            Timestamp = DateTime.UtcNow
        };

        // Use standard JSON naming (camelCase)
        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var json = JsonSerializer.Serialize(response, jsonOptions);

        return context.Response.WriteAsync(json);
    }
}