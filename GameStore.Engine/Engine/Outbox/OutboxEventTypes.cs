namespace GameStore.Engine.Engine.Outbox;

public static class OutboxEventTypes
{
    public const string GameCreated = "GameCreated";
    public const string GameUpdated = "GameUpdated";
    public const string GameDeleted = "GameDeleted";
    public const string GameViewed = "GameViewed";

    public const string PublisherCreated = "PublisherCreated";
    public const string PublisherUpdated = "PublisherUpdated";
    public const string PublisherDeleted = "PublisherDeleted";

    public const string GenreCreated = "GenreCreated";
    public const string GenreUpdated = "GenreUpdated";
    public const string GenreDeleted = "GenreDeleted";

    public const string PlatformCreated = "PlatformCreated";
    public const string PlatformUpdated = "PlatformUpdated";
    public const string PlatformDeleted = "PlatformDeleted";

    public const string CommentAdded = "CommentAdded";
    public const string CommentUpdated = "CommentUpdated";
    public const string CommentDeleted = "CommentDeleted";

    public const string GameGenresChanged = "GameGenresChanged";
    public const string GamePlatformsChanged = "GamePlatformsChanged";
}