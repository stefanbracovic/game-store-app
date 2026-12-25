namespace GameStore.Repository.Enums;

public enum Permission
{
    ViewGame,
    AddGame,
    UpdateGame,
    DeleteGame,

    ViewDeletedGames,
    EditDeletedGames,

    ManageUsers,
    ManageRoles,

    ManageComments,
    BanUsersFromCommenting,

    EditOrders,
    ViewOrderHistory,
    ShipPaidOrders,

    CommentGame,
    BuyGame,
    Name,
}