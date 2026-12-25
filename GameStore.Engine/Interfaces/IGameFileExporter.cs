using GameStore.Engine.DTO;

namespace GameStore.Engine.Interfaces;

public interface IGameFileExporter
{
    string ContentType { get; }

    string FileExtension { get; }

    byte[] Export(GameDto game);
}
