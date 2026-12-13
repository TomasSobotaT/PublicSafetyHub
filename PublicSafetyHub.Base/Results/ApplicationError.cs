namespace PublicSafetyHub.Base.Results;

public class ApplicationError(ErrorType type, string message, string code = null)
{
    public ErrorType Type { get; } = type;

    public string Message { get; } = message;

    public string Code { get; } = code;
}
