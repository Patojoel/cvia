using Microsoft.Extensions.Logging;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Garde tout ce qu'un journal recevrait : le message, ses valeurs nommées et l'exception, à tous les niveaux.</summary>
public sealed class CapturedLogs : ILoggerProvider
{
    private readonly List<(LogLevel Level, string Category, string Text)> _entries = [];

    public IReadOnlyList<(LogLevel Level, string Category, string Text)> Entries
    {
        get { lock (_entries) { return [.. _entries]; } }
    }

    public string Everything => string.Join("\n", Entries.Select(entry => entry.Text));

    public ILogger CreateLogger(string categoryName) => new Logger(this, categoryName);

    public void Dispose()
    {
    }

    private sealed class Logger(CapturedLogs logs, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
        {
            Add(LogLevel.Trace, Describe(state));
            return null;
        }

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Add(logLevel, $"{formatter(state, exception)} {Describe(state)} {exception}");

        private static string Describe<TState>(TState state) =>
            state is IEnumerable<KeyValuePair<string, object?>> pairs
                ? string.Join(" ", pairs.Select(pair => $"{pair.Key}={pair.Value}"))
                : state?.ToString() ?? "";

        private void Add(LogLevel level, string text)
        {
            lock (logs._entries)
            {
                logs._entries.Add((level, category, text));
            }
        }
    }
}