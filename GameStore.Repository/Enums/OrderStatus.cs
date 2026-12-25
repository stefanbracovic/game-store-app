namespace GameStore.Repository.Enums;

public enum OrderStatus
{
    Open = 0,       // Games are in the cart
    Checkout = 1,   // Payment is started
    Paid = 2,       // Payment performed successfully
    Cancelled = 3, // Payment performed with errors
    Shipped = 4,
}
