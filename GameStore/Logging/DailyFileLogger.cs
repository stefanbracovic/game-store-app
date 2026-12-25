namespace GameStore.Logging;

public sealed class DailyFileLogger(string? logDirectory, string filePrefix, string category) : ILogger, IDisposable
{
    private readonly string _logDirectory = string.IsNullOrWhiteSpace(logDirectory)
            ? Path.Combine(AppContext.BaseDirectory, "Logs")
            : logDirectory;

    private readonly string _filePrefix = filePrefix ?? throw new ArgumentNullException(nameof(filePrefix));
    private readonly string _category = category ?? throw new ArgumentNullException(nameof(category));
    private bool _disposed;

    private static readonly object _fileLock = new();

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!_disposed)
        {
            ArgumentNullException.ThrowIfNull(formatter);

            var logFile = Path.Combine(
                _logDirectory,
                $"{_filePrefix}-{DateTime.UtcNow:yyyy-MM-dd}.txt");

            var message = $"{DateTime.UtcNow:O} [{logLevel}] {_category}: {formatter(state, exception)}";

            if (exception != null)
            {
                message += Environment.NewLine + exception;
            }

            Directory.CreateDirectory(_logDirectory);

            // Thread-safe file write
            lock (_fileLock)
            {
                using var stream = new FileStream(logFile, FileMode.Append, FileAccess.Write, FileShare.Read);
                using var writer = new StreamWriter(stream);
                writer.WriteLine(message);
            }
        }
        else
        {
            throw new ObjectDisposedException(nameof(DailyFileLogger));
        }
    }

    IDisposable ILogger.BeginScope<TState>(TState state) => NullScope.Instance;

    public void Dispose()
    {
        _disposed = true;
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();

        private NullScope()
        {
        }

        public void Dispose()
        {
            // Nothing to dispose
        }
    }
}
