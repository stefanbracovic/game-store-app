namespace GameStore.Logging;

public sealed class DailyFileLoggerProvider(string logDirectory, string filePrefix) : ILoggerProvider
{
    private readonly string _logDirectory = logDirectory ?? throw new ArgumentNullException(nameof(logDirectory));
    private readonly string _filePrefix = filePrefix ?? throw new ArgumentNullException(nameof(filePrefix));
    private bool _disposed;

    public ILogger CreateLogger(string categoryName)
    {
        return _disposed
            ? throw new ObjectDisposedException(nameof(DailyFileLoggerProvider))
            : (ILogger)new DailyFileLogger(_logDirectory, _filePrefix, categoryName);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _disposed = true;
        }
    }
}