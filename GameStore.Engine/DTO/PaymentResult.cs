namespace GameStore.Engine.DTO;

public record PaymentResult(string PaymentMethod, object? Details = null)
{
    public static explicit operator PaymentResult(string v)
    {
        throw new NotImplementedException();
    }
}
