namespace GameStore.Repository.Mongo;

public sealed class MongoReadModelOptions
{
    public string DatabaseName { get; set; } = null!;

    public string GamesCollection { get; set; } = null!;

    public string CommentsCollection { get; set; } = null!;

    public bool Enabled { get; set; }
}