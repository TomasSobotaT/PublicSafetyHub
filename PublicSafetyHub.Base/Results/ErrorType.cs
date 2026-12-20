namespace PublicSafetyHub.Base.Results;

public enum ErrorType
{
    Validation,
    Unauthorized,
    Forbidden,
    NotFound,
    Unavailable,
    Conflict,
    TooManyRequests
}
