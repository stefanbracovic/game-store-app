namespace GameStore.Engine.DTO;

public static class GameQueryOptions
{
    public static readonly string[] PaginationOptions =
    [
        "10",
        "20",
        "50",
        "100",
        "all"
    ];

    public static readonly string[] SortingOptions =
    [
        "Most popular",
        "Most commented",
        "Price ASC",
        "Price DESC",
        "New"
    ];

    public static readonly string[] PublishDateOptions =
    [
        "last week",
        "last month",
        "last year",
        "2 years",
        "3 years"
    ];
}