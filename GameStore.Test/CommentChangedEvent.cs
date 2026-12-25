using GameStore.Repository.Mongo;
using GameStore.Repository.Mongo.Documents;
using MongoDB.Driver;
using Moq;
using Xunit;

namespace GameStore.Test;

public sealed class CommentChangedEvent
{
    public Guid CommentId { get; init; }

    public Guid GameId { get; init; }

    public string GameKey { get; init; } = null!;

    public string Name { get; init; } = null!;

    public string Body { get; init; } = null!;

    public long Version { get; init; }
}
