using CvIa.Application.Ai.Ports;
using CvIa.Domain.Ai;

using Microsoft.Extensions.AI;

namespace CvIa.IntegrationTests.Infrastructure;

/// <summary>Un modèle qui rend les réponses prévues, dans l'ordre, sans réseau. Il garde les consignes reçues.</summary>
internal sealed class FakeChatClient : IChatClient
{
    private readonly Queue<(string? Text, int? Input, int? Output)> _answers = new();

    public List<string> Instructions { get; } = [];

    public ChatOptions? Options { get; private set; }

    /// <summary>Les jetons de réflexion, comptés à part par le fournisseur.</summary>
    public long? Reasoning { get; set; }

    /// <summary>Ce qui arrive ailleurs pendant que le modèle répond.</summary>
    public Func<Task>? BeforeAnswer { get; set; }

    public FakeChatClient Answers(string text, int? input = 3200, int? output = 1100)
    {
        _answers.Enqueue((text, input, output));
        return this;
    }

    public FakeChatClient Fails()
    {
        _answers.Enqueue((null, null, null));
        return this;
    }

    public async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        Instructions.Add(messages.First().Text);
        Options = options;
        if (BeforeAnswer is { } happens)
        {
            await happens();
        }

        var (text, input, output) = _answers.Dequeue();
        if (text is null)
        {
            throw new HttpRequestException("indisponible");
        }

        return new ChatResponse(new ChatMessage(ChatRole.Assistant, text))
        {
            ModelId = "model-a",
            Usage = input is null ? null : new UsageDetails { InputTokenCount = input, OutputTokenCount = output, ReasoningTokenCount = Reasoning },
        };
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException();

    public object? GetService(Type serviceType, object? serviceKey = null) => null;

    public void Dispose()
    {
    }
}

internal sealed class RecordingAiCallLog : IAiCallLog
{
    public List<AiCallResult> Calls { get; } = [];

    public Task Record(AiCallResult call)
    {
        Calls.Add(call);
        return Task.CompletedTask;
    }
}