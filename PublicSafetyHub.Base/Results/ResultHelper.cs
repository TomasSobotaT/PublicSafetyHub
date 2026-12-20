namespace PublicSafetyHub.Base.Results;

public static class ResultHelper
{
    public static ApplicationError Validation(string message, string code = null) => new(ErrorType.Validation, message, code);

    public static ApplicationError Unauthorized(string message) => new(ErrorType.Unauthorized, message);

    public static ApplicationError Forbidden(string message, string code = null) => new(ErrorType.Forbidden, message, code);

    public static ApplicationError NotFound(string message) => new(ErrorType.NotFound, message);

    public static ApplicationError Unavailable(string message, string code = null) => new(ErrorType.Unavailable, message, code);

    public static ApplicationError Conflict(string message) => new(ErrorType.Conflict, message);

    public static ApplicationError TooManyRequests(string message) => new(ErrorType.TooManyRequests, message);
}
