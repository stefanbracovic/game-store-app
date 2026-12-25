namespace GameStore.Engine.Exceptions;

public sealed class ValidationDomainException(string message) : Exception(message)
{
}
