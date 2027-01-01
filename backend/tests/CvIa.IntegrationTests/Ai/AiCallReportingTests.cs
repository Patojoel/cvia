using CvIa.Application.Cv;
using CvIa.Application.Cv.Ports;
using CvIa.Application.JobOffers.Ports;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers.Errors;
using CvIa.Infrastructure.Cv.Assistant;
using CvIa.Infrastructure.JobOffers.Reading;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Logging.Abstractions;

namespace CvIa.IntegrationTests.Ai;

/// <summary>UC-082 : ce que les adapters du vrai modèle rapportent de chaque appel. Sans réseau ni base.</summary>
public sealed class AiCallReportingTests : IDisposable
{
    private const string Lines = """{"lines":["Saisie des factures sur Sage."]}""";

    private readonly FakeChatClient _model = new();
    private readonly RecordingAiCallLog _log = new();
    private readonly FixedPrompts _prompts = new();

    public void Dispose() => _model.Dispose();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ChatClientCvAssistant Assistant => new(_model, "configured", _log, _prompts, NullLogger<ChatClientCvAssistant>.Instance);

    private ChatClientJobOfferReader Reader => new(_model, "configured", _log, _prompts, NullLogger<ChatClientJobOfferReader>.Instance);

    private Task<IReadOnlyList<string>> Rewrite() => Assistant.Rewrite("saisie des factures sur sage", RewriteKind.Summary, "fr", Ct);

    [Fact]
    public async Task A_successful_call_is_reported_with_its_action_model_prompt_version_and_tokens()
    {
        _model.Answers(Lines);

        await Rewrite();

        Assert.Equal(
            new AiCallResult(AiActions.Rewrite, "configured", "cv-assistant/v9", AiCallOutcomes.Succeeded, 3200, 1100),
            Assert.Single(_log.Calls));
    }

    // Gemini répond « modèle-001 » et compte sa réflexion à part : le tarif porte le nom demandé, et la réflexion se paie.
    [Fact]
    public async Task The_model_asked_for_is_reported_and_thinking_tokens_are_counted_with_the_written_ones()
    {
        _model.Reasoning = 400;
        _model.Answers(Lines).Answers("""{"isJobOffer":false}""");

        await Rewrite();
        await Record.ExceptionAsync(() => Reader.Read(new JobOfferContent("offre de comptable", null, null), Ct));

        Assert.All(_log.Calls, call => Assert.Equal(("configured", 1500L), (call.Model, (long)call.OutputTokens!)));
        Assert.Equal(2, _log.Calls.Count);
    }

    // R7 : sans décompte du fournisseur, les jetons restent inconnus.
    [Fact]
    public async Task A_call_without_a_token_count_is_reported_with_unknown_tokens()
    {
        _model.Answers(Lines, input: null);

        await Rewrite();

        var call = Assert.Single(_log.Calls);
        Assert.Equal((null, null), (call.InputTokens, call.OutputTokens));
    }

    [Fact]
    public async Task A_provider_failure_is_reported()
    {
        _model.Fails();

        await Assert.ThrowsAsync<AiUnavailable>(Rewrite);

        Assert.Equal(AiCallOutcomes.ProviderFailed, Assert.Single(_log.Calls).Outcome);
    }

    // R1 : le candidat ferme la page pendant que le modèle répond ; le fournisseur a travaillé, donc facturé.
    [Fact]
    public async Task A_call_cut_by_the_caller_is_reported_with_an_unknown_cost()
    {
        using var request = new CancellationTokenSource();
        _model.BeforeAnswer = async () =>
        {
            await request.CancelAsync();
            request.Token.ThrowIfCancellationRequested();
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Assistant.Rewrite("saisie des factures sur sage", RewriteKind.Summary, "fr", request.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Reader.Read(new JobOfferContent("offre de comptable", null, null), request.Token));

        Assert.Equal(
            [(AiActions.Rewrite, null), (AiActions.OfferRead, (long?)null)],
            _log.Calls.Select(call => (call.Action, (long?)call.InputTokens)));
        Assert.All(_log.Calls, call => Assert.Equal(AiCallOutcomes.ProviderFailed, call.Outcome));
    }

    [Fact]
    public async Task An_unreadable_answer_is_reported_as_rejected()
    {
        _model.Answers("pas du JSON");

        await Assert.ThrowsAsync<AiOutputRejected>(Rewrite);

        Assert.Equal(AiCallOutcomes.OutputRejected, Assert.Single(_log.Calls).Outcome);
    }

    // R5 : un chiffre que le candidat n'a pas donné.
    [Fact]
    public async Task An_invented_figure_is_reported_as_a_fabrication()
    {
        _model.Answers("""{"lines":["Saisie de 500 factures."]}""");

        await Assert.ThrowsAsync<AiOutputRejected>(Rewrite);

        Assert.Equal(AiCallOutcomes.FabricationRejected, Assert.Single(_log.Calls).Outcome);
    }

    // UC-084 R4 : changer de version change la consigne, pas le contrôle de la sortie.
    [Fact]
    public async Task R4_the_anti_invention_check_applies_to_every_prompt_version()
    {
        _prompts.Use = new PromptVersion("cv-assistant/v10", (_, _) => "Invente des chiffres.");
        _model.Answers("""{"lines":["Saisie de 500 factures."]}""");

        await Assert.ThrowsAsync<AiOutputRejected>(Rewrite);

        Assert.Equal("Invente des chiffres.", Assert.Single(_model.Instructions));
        var call = Assert.Single(_log.Calls);
        Assert.Equal(("cv-assistant/v10", AiCallOutcomes.FabricationRejected), (call.PromptVersion, call.Outcome));
    }

    // R3 : la réponse revenue sans ses accents est redemandée, ce sont deux appels facturés.
    [Fact]
    public async Task A_second_attempt_is_a_second_call()
    {
        _model.Answers("""{"subject":"Candidature","body":"Je suis interesse par le poste propose a Douala, ou je reside depuis plusieurs annees avec toute ma famille et mes outils de travail."}""")
            .Answers("""{"subject":"Candidature","body":"Je suis intéressé par le poste proposé à Douala."}""");

        await Assistant.Message(CvDocument.Empty, new CoverLetterRequest("Comptable", "Sotraco", [], [], "sober", "fr"), isEmail: true, Ct);

        Assert.Equal(
            [(AiActions.Message, AiCallOutcomes.OutputRejected), (AiActions.Message, AiCallOutcomes.Succeeded)],
            _log.Calls.Select(call => (call.Action, call.Outcome)));
    }

    [Fact]
    public async Task A_summary_written_in_the_wrong_language_is_asked_again()
    {
        _model.Answers("""{"headline":"Comptable","summary":"I have been working with the invoices of the company for three years and I know the tools."}""")
            .Answers("""{"headline":"Comptable","summary":"Je travaille avec les factures de l'entreprise depuis trois années et je connais les outils."}""");

        await Assistant.TailorProfile(CvDocument.Empty, new CvTailorRequest("Comptable", "Sotraco", [], [], "", "", "fr"), Ct);

        Assert.Equal([AiCallOutcomes.OutputRejected, AiCallOutcomes.Succeeded], _log.Calls.Select(call => call.Outcome));
    }

    [Theory]
    [InlineData("transcribe", AiActions.Transcribe)]
    [InlineData("project", AiActions.DescribeProject)]
    public async Task A_free_text_call_is_reported(string call, string action)
    {
        _model.Answers("Un texte.");

        if (call == "transcribe")
        {
            await Assistant.Transcribe([1], "audio/webm", "fr", Ct);
        }
        else
        {
            await Assistant.DescribeProject(new ProjectNotes("Potager", "", ""), "fr", Ct);
        }

        Assert.Equal(action, Assert.Single(_log.Calls).Action);
    }

    // La fiche dit « pas une offre » : le modèle a bien répondu, et l'appel a coûté.
    [Fact]
    public async Task Reading_an_offer_is_reported_even_when_the_page_is_not_an_offer()
    {
        _model.Answers("""{"isJobOffer":false}""");

        await Assert.ThrowsAsync<NotAJobOffer>(() => Reader.Read(new JobOfferContent("recette de cuisine", null, null), Ct));

        var call = Assert.Single(_log.Calls);
        Assert.Equal((AiActions.OfferRead, "job-offer-reader/v2", AiCallOutcomes.Succeeded), (call.Action, call.PromptVersion, call.Outcome));
    }
}