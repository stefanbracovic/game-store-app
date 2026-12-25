namespace GameStore.Engine.Exceptions;

public sealed class NotFoundException(string message) : Exception(message)
{
}