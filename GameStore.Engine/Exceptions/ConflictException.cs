namespace GameStore.Engine.Exceptions;

public sealed class ConflictException(string message) : Exception(message)
{
}
