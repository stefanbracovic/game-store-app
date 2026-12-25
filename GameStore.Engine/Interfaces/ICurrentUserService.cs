namespace GameStore.Engine.Interfaces;

public interface ICurrentUserService
{
    Guid GetUserId();

    string? GetUserName();

    bool IsAuthenticated();
}