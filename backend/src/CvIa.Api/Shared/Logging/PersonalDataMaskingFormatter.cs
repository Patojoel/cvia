using Serilog.Events;
using Serilog.Formatting;

namespace CvIa.Api.Shared.Logging;

/// <summary>
/// Masque les exceptions avant l'écriture : un enricher ne peut pas remplacer <c>LogEvent.Exception</c>.
/// Le texte complet (type, message, exceptions internes, pile) est masqué et rendu tel quel.
/// </summary>
internal sealed class PersonalDataMaskingFormatter(ITextFormatter inner) : ITextFormatter
{
    public void Format(LogEvent logEvent, TextWriter output)
    {
        if (logEvent.Exception is null)
        {
            inner.Format(logEvent, output);
            return;
        }

        var masked = new LogEvent(
            logEvent.Timestamp,
            logEvent.Level,
            new MaskedException(PersonalDataMaskingEnricher.MaskText(logEvent.Exception.ToString())),
            logEvent.MessageTemplate,
            logEvent.Properties.Select(p => new LogEventProperty(p.Key, p.Value)),
            logEvent.TraceId ?? default,
            logEvent.SpanId ?? default);
        inner.Format(masked, output);
    }

    private sealed class MaskedException : Exception
    {
        private readonly string _text;

        public MaskedException(string text)
            : base(text) => _text = text;

        public override string ToString() => _text;
    }
}