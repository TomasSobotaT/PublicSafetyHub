namespace PublicSafetyHub.Base.UserContext;

public interface IHttpUserContext
{
    bool IsAuthenticated();

    int? GetUserId();
}
