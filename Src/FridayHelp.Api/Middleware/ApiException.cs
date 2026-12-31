namespace FridayHelp.Api.Middleware;

/// <summary>
/// Unified application error. Every failure path in the API throws this
/// and the ExceptionHandlingMiddleware turns it into the standard JSON body:
/// { code, message, details }.
/// </summary>
public class ApiException : Exception
{
    public int StatusCode { get; }
    public string Code { get; }
    public object? Details { get; }

    public ApiException(int statusCode, string code, string message, object? details = null)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
        Details = details;
    }

    public static ApiException BadRequest(string code, string message, object? details = null)
        => new(StatusCodes.Status400BadRequest, code, message, details);

    public static ApiException Unauthorized(string code, string message, object? details = null)
        => new(StatusCodes.Status401Unauthorized, code, message, details);

    public static ApiException Forbidden(string code, string message, object? details = null)
        => new(StatusCodes.Status403Forbidden, code, message, details);

    public static ApiException NotFound(string code, string message, object? details = null)
        => new(StatusCodes.Status404NotFound, code, message, details);

    public static ApiException Conflict(string code, string message, object? details = null)
        => new(StatusCodes.Status409Conflict, code, message, details);
}
