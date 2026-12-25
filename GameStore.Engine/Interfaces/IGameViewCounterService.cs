namespace GameStore.Engine.Interfaces;

public interface IGameViewCounterService
{
    Task IncrementAsync(string gameKey);
}