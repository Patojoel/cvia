using System.Net;
using System.Text;
using System.Text.Json;

using CvIa.Application.Cv;
using CvIa.Application.Identity.Ports;
using CvIa.Application.JobApplications.Ports;
using CvIa.Domain.Cv;
using CvIa.Domain.JobApplications.Errors;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.Cv.Persistence;
using CvIa.Infrastructure.Identity.Deletion;
using CvIa.Infrastructure.Identity.Persistence;
using CvIa.Infrastructure.JobApplications;
using CvIa.Infrastructure.JobApplications.Mailing;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-090 à UC-092 en E2E : postuler par e-mail ou noter un envoi, suivre, relancer, supprimer. L'envoi réel est remplacé par un expéditeur
/// qui garde les messages et peut tomber en panne.
/// </summary>
public sealed class JobApplicationsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);

    private const string OfferText = """
        Comptable confirmé
        Entreprise : Sotrac
        Lieu : Douala
        La société recrute un comptable pour son siège.
        - Tenir la comptabilité générale
        - Préparer les déclarations fiscales
        Compétences : Sage, Excel, fiscalité
        Diplôme : Licence en comptabilité
        Expérience : 3 ans
        Contact : recrutement@sotrac.cm
        WhatsApp : +237 699 00 00 00
        Date limite : 2027-01-15
        """;

    private static readonly CvDocument GlobalCv = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Assistante", "Douala", "699000000", ""),
        Summary = "Assistante administrative depuis 2021.",
        Experiences =
        [
            new CvExperience("Aide-comptable", "Sotraco", "Douala", "2021-01", "", ["Saisie des factures sur Sage", "Rapprochements bancaires"]),
        ],
        Skills = ["Word", "Sage", "Excel"],
    };

    private readonly RecordingOtpSender _otp = new();
    private readonly RecordingApplicationMailer _mailer = new();
    private readonly FakeTimeProvider _time = new(Start);
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
            services.RemoveAll<IApplicationMailer>();
            services.AddSingleton<IApplicationMailer>(_mailer);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
            services.RemoveAll<IHostedService>();
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task UC090_a_candidate_applies_by_email_with_the_tailored_cv_and_follows_it()
    {
        var access = await SignUpWithGlobalCv();
        var cvId = await ReadyTailoredCv(access);
        var toSend = Assert.Single((await List(access)).GetProperty("toSend").EnumerateArray().ToList());
        Assert.Equal("2027-01-15", toSend.GetProperty("deadline").GetString());
        var offerId = toSend.GetProperty("offerId").GetGuid();

        var draft = await Read(access, $"/api/v1/me/job-offers/{offerId}/application-draft?tailoredCvId={cvId}");
        Assert.Equal("email", draft.GetProperty("channel").GetString());
        Assert.Equal("recrutement@sotrac.cm", draft.GetProperty("recipientEmail").GetString());
        Assert.Equal("+237699000000", draft.GetProperty("recipientPhone").GetString());
        Assert.Equal("Candidature : Comptable confirmé, Awa Ngono", draft.GetProperty("subject").GetString());
        Assert.Equal("612345678@mail.cm", draft.GetProperty("replyTo").GetString());
        Assert.False(draft.GetProperty("hasLetter").GetBoolean());

        var (id, sendId) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        using var sent = await Apply(access, offerId, cvId, id: id, sendId: sendId, recipient: "recrutement@sotrac.cm");
        Assert.Equal(HttpStatusCode.Created, sent.StatusCode);
        using var again = await Apply(access, offerId, cvId, id: id, sendId: sendId, recipient: "recrutement@sotrac.cm");
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);

        var mail = Assert.Single(_mailer.Sent);
        Assert.Equal(("recrutement@sotrac.cm", "612345678@mail.cm", "Awa Ngono"), (mail.To, mail.ReplyTo, mail.SenderName));
        var attachment = Assert.Single(mail.Attachments);
        Assert.Equal("Awa_Ngono_CV.pdf", attachment.FileName);
        Assert.True(attachment.Content.AsSpan().StartsWith("%PDF"u8));

        var list = await List(access);
        Assert.Equal(1, list.GetProperty("sentThisMonth").GetInt32());
        Assert.Equal(0, list.GetProperty("toSend").GetArrayLength());
        var card = Assert.Single(list.GetProperty("sent").EnumerateArray().ToList());
        Assert.Equal(("Comptable confirmé", "Sotrac", "sent", "email", 1), (
            card.GetProperty("title").GetString(), card.GetProperty("company").GetString(), card.GetProperty("stage").GetString(),
            card.GetProperty("channel").GetString(), card.GetProperty("sends").GetInt32()));
        var application = await Read(access, $"/api/v1/me/applications/{id}");
        Assert.Equal("Voici mon CV.", application.GetProperty("sends")[0].GetProperty("body").GetString());
        Assert.Equal(cvId, application.GetProperty("tailoredCvId").GetGuid());
    }

    [Fact]
    public async Task UC090_R2_an_offer_has_one_application()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        using var first = await Apply(access, offerId, null, channel: "whatsapp", recipient: "");
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Empty(_mailer.Sent);

        await AssertRefused(HttpStatusCode.Conflict, "APPLICATION_ALREADY_EXISTS", await Apply(access, offerId, null));
        Assert.Empty(_mailer.Sent);
    }

    [Fact]
    public async Task UC090_R8_when_the_email_does_not_leave_nothing_is_shown_as_sent_and_the_candidate_can_retry()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        _mailer.FailWith = new ApplicationNotSent();

        await AssertRefused(HttpStatusCode.ServiceUnavailable, "APPLICATION_NOT_SENT", await Apply(access, offerId, null));
        Assert.Equal(0, (await List(access)).GetProperty("sent").GetArrayLength());

        _mailer.FailWith = null;
        using var retried = await Apply(access, offerId, null);
        Assert.Equal(HttpStatusCode.Created, retried.StatusCode);
        Assert.Single(_mailer.Sent);
    }

    [Fact]
    public async Task UC090_R7_an_email_that_may_have_left_still_counts_in_the_daily_limit()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        _mailer.CutAfterSending = true;
        for (var i = 0; i < 10; i++)
        {
            await AssertRefused(HttpStatusCode.ServiceUnavailable, "APPLICATION_SEND_UNCERTAIN", await Apply(access, offerId, null));
        }

        Assert.Equal(0, (await List(access)).GetProperty("sent").GetArrayLength());
        await AssertRefused(HttpStatusCode.UnprocessableEntity, "APPLICATION_DAILY_LIMIT", await Apply(access, offerId, null));
        Assert.Equal(10, _mailer.Sent.Count);

        // Couper la requête n'arrête pas une remise commencée.
        Assert.False(_mailer.WasCancellable);

        // Passé 24 heures, ces envois ne servent plus : ils sont effacés.
        _time.Advance(TimeSpan.FromHours(25));
        await _factory.Services.GetRequiredService<ExpiredContactsPurger>().RunOnce(TestContext.Current.CancellationToken);
        using var scope = _factory.Services.CreateScope();
        Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().JobApplicationSends.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UC090_R7_simultaneous_emails_do_not_pass_the_daily_limit()
    {
        var access = await SignUpWithGlobalCv();
        var offers = new List<Guid>();
        for (var i = 0; i < 13; i++)
        {
            offers.Add(await ReadyOffer(access));
        }

        var answers = await Task.WhenAll(offers.Select(offerId => Apply(access, offerId, null)));

        Assert.Equal(10, answers.Count(a => a.StatusCode == HttpStatusCode.Created));
        Assert.Equal(3, answers.Count(a => a.StatusCode == HttpStatusCode.UnprocessableEntity));
        Assert.Equal(10, _mailer.Sent.Count);
        foreach (var answer in answers)
        {
            answer.Dispose();
        }
    }

    [Fact]
    public async Task UC090_R6_without_a_verified_email_the_email_is_refused_but_whatsapp_works()
    {
        var access = await SignUpWithGlobalCv();
        await Sql("UPDATE user_emails SET verified_at = NULL");
        var offerId = await ReadyOffer(access);

        Assert.Equal(JsonValueKind.Null, (await Read(access, $"/api/v1/me/job-offers/{offerId}/application-draft")).GetProperty("replyTo").ValueKind);
        await AssertRefused(HttpStatusCode.UnprocessableEntity, "APPLICATION_EMAIL_NOT_VERIFIED", await Apply(access, offerId, null));
        using var whatsApp = await Apply(access, offerId, null, channel: "whatsapp", recipient: "+237699000000");
        Assert.Equal(HttpStatusCode.Created, whatsApp.StatusCode);
    }

    [Fact]
    public async Task UC090_R7_the_daily_limit_also_counts_the_deleted_applications()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        for (var i = 0; i < 10; i++)
        {
            var id = Guid.CreateVersion7();
            using var sent = await Apply(access, offerId, null, id: id);
            Assert.Equal(HttpStatusCode.Created, sent.StatusCode);
            using var deleted = await Send(access, HttpMethod.Delete, $"/api/v1/me/applications/{id}");
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        }

        await AssertRefused(HttpStatusCode.UnprocessableEntity, "APPLICATION_DAILY_LIMIT", await Apply(access, offerId, null));
        Assert.Equal(10, _mailer.Sent.Count);

        // UC-091 R5 : il ne reste que la date et le canal de chaque envoi.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        Assert.Equal(10, await db.JobApplicationSends.CountAsync(s => s.Recipient == "" && s.ApplicationId == null, TestContext.Current.CancellationToken));
        Assert.Equal(0, await db.JobApplicationMessages.CountAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task UC011_erasing_the_account_erases_its_applications()
    {
        var access = await SignUpWithGlobalCv();
        var id = Guid.CreateVersion7();
        using var sent = await Apply(access, await ReadyOffer(access), null, id: id);
        Assert.Equal(HttpStatusCode.Created, sent.StatusCode);
        using var step = await Step(access, id, "refused", null);
        await Sql("INSERT INTO user_deletions (user_id, requested_at, confirmed_by) SELECT id, '2026-12-24T09:00:00Z', 'sms' FROM users");

        _time.Advance(TimeSpan.FromDays(31));
        using var scope = _factory.Services.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<AccountPurger>().RunOnce(TestContext.Current.CancellationToken));

        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        Assert.Equal(0, await db.JobApplications.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, await db.JobApplicationSends.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, await db.JobApplicationMessages.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, await db.JobApplicationSteps.CountAsync(TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("rh@sotrac.cm,autre@mail.cm", "Voici mon CV.", "APPLICATION_RECIPIENT_INVALID")]
    [InlineData("rh@sotrac.cm", "   .   ", null)]
    public async Task UC090_R5_only_one_well_formed_recipient(string recipient, string message, string? code)
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);

        using var answer = await Apply(access, offerId, null, recipient: recipient, body: message);

        if (code is null)
        {
            Assert.Equal(HttpStatusCode.Created, answer.StatusCode);
            return;
        }

        Assert.Equal(HttpStatusCode.UnprocessableEntity, answer.StatusCode);
        Assert.Equal(code, (await Body(answer)).GetProperty("code").GetString());
        Assert.Empty(_mailer.Sent);
    }

    [Fact]
    public async Task UC091_the_candidate_notes_an_interview_then_an_answer_and_a_note()
    {
        var access = await SignUpWithGlobalCv();
        var id = Guid.CreateVersion7();
        using (await Apply(access, await ReadyOffer(access), null, id: id))
        {
        }

        await AssertRefused(HttpStatusCode.UnprocessableEntity, "APPLICATION_STEP_INVALID", await Step(access, id, "interview", null));
        using var interview = await Step(access, id, "interview", Start.AddDays(5));
        Assert.Equal(HttpStatusCode.OK, interview.StatusCode);
        var version = (await Body(interview)).GetProperty("version").GetInt32();
        var card = (await List(access)).GetProperty("sent")[0];
        Assert.Equal("interview", card.GetProperty("stage").GetString());
        Assert.Equal(Start.AddDays(5), card.GetProperty("interviewAt").GetDateTimeOffset());

        using var note = await Note(access, id, version, "Demander Mme Mbarga");
        Assert.Equal(HttpStatusCode.OK, note.StatusCode);
        using var stale = await Note(access, id, version, "Autre");
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        _time.Advance(TimeSpan.FromMinutes(1));
        using var refused = await Step(access, id, "refused", null);
        var application = await Read(access, $"/api/v1/me/applications/{id}");
        Assert.Equal(("refused", "Demander Mme Mbarga", 2), (
            application.GetProperty("stage").GetString(), application.GetProperty("note").GetString(), application.GetProperty("steps").GetArrayLength()));
        Assert.Equal(JsonValueKind.Null, application.GetProperty("interviewAt").ValueKind);
    }

    [Fact]
    public async Task UC092_after_7_days_a_follow_up_is_due_and_sent_with_the_cv()
    {
        var access = await SignUpWithGlobalCv();
        var cvId = await ReadyTailoredCv(access);
        var offerId = (await List(access)).GetProperty("toSend")[0].GetProperty("offerId").GetGuid();
        var id = Guid.CreateVersion7();
        using (await Apply(access, offerId, cvId, id: id))
        {
        }

        await AssertRefused(HttpStatusCode.UnprocessableEntity, "FOLLOW_UP_TOO_SOON", await FollowUp(access, id));
        Assert.Single(_mailer.Sent);

        // Le CV adapté supprimé depuis : le CV global le remplace.
        using (await Send(access, HttpMethod.Delete, $"/api/v1/me/tailored-cvs/{cvId}"))
        {
        }

        _time.Advance(TimeSpan.FromDays(7));
        access = await SignUp();
        Assert.True((await List(access)).GetProperty("sent")[0].GetProperty("isFollowUpDue").GetBoolean());
        var draft = await Read(access, $"/api/v1/me/applications/{id}/follow-up-draft");
        Assert.Contains("le 24 décembre", draft.GetProperty("emailBody").GetString(), StringComparison.Ordinal);
        Assert.Equal("rh@sotrac.cm", draft.GetProperty("recipientEmail").GetString());

        using var followed = await FollowUp(access, id);
        Assert.Equal(HttpStatusCode.OK, followed.StatusCode);
        Assert.Equal(2, _mailer.Sent.Count);
        Assert.Single(_mailer.Sent[^1].Attachments);
        var card = (await List(access)).GetProperty("sent")[0];
        Assert.False(card.GetProperty("isFollowUpDue").GetBoolean());
        Assert.Equal(2, card.GetProperty("sends").GetInt32());
    }

    [Fact]
    public async Task Ownership_another_account_finds_nothing_and_cannot_apply_with_what_is_not_its_own()
    {
        var owner = await SignUpWithGlobalCv();
        var cvId = await ReadyTailoredCv(owner);
        var offerId = (await List(owner)).GetProperty("toSend")[0].GetProperty("offerId").GetGuid();
        var id = Guid.CreateVersion7();
        using (await Apply(owner, offerId, cvId, id: id))
        {
        }

        var stranger = await SignUpWithGlobalCv("698765432");
        var strangerOffer = await ReadyOffer(stranger);
        Assert.Equal(0, (await List(stranger)).GetProperty("sent").GetArrayLength());
        foreach (var (method, url, json) in new (HttpMethod, string, string?)[]
        {
            (HttpMethod.Get, $"/api/v1/me/applications/{id}", null),
            (HttpMethod.Get, $"/api/v1/me/applications/{id}/follow-up-draft", null),
            (HttpMethod.Get, $"/api/v1/me/job-offers/{offerId}/application-draft", null),
            (HttpMethod.Get, $"/api/v1/me/job-offers/{strangerOffer}/application-draft?tailoredCvId={cvId}", null),
            (HttpMethod.Put, $"/api/v1/me/applications/{id}/note", """{"version":0,"note":"Volé"}"""),
            (HttpMethod.Delete, $"/api/v1/me/applications/{id}", null),
        })
        {
            using var response = await Send(stranger, method, url, json);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        await AssertRefused(HttpStatusCode.NotFound, "APPLICATION_NOT_FOUND", await Step(stranger, id, "refused", null));
        await AssertRefused(HttpStatusCode.NotFound, "APPLICATION_NOT_FOUND", await FollowUp(stranger, id));
        await AssertRefused(HttpStatusCode.NotFound, "JOB_OFFER_NOT_FOUND", await Apply(stranger, offerId, null));
        await AssertRefused(HttpStatusCode.NotFound, "TAILORED_CV_NOT_FOUND", await Apply(stranger, strangerOffer, cvId));

        // Un id déjà pris par un autre compte : 409, et aucun e-mail ne part.
        using var taken = await Apply(stranger, strangerOffer, null, id: id);
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Single(_mailer.Sent);
    }

    [Fact]
    public void UC090_R9_the_email_says_who_wrote_it_and_the_answer_goes_to_the_candidate()
    {
        var mail = SmtpApplicationMailer.Build(
            new ApplicationMail("Awa Ngono <pirate@mail.cm>", "awa@mail.cm", "rh@sotrac.cm", "Candidature", "Bonjour", false,
                [new ApplicationAttachment("Awa_Ngono_CV.pdf", "application/pdf", "%PDF"u8.ToArray())]),
            "CV IA <no-reply@cvia.local>");

        Assert.Equal("no-reply@cvia.local", Assert.Single(mail.From.Mailboxes).Address);
        Assert.Equal("Awa Ngono piratemail.cm via CV IA", Assert.Single(mail.From.Mailboxes).Name);
        Assert.Equal("awa@mail.cm", Assert.Single(mail.ReplyTo.Mailboxes).Address);
        Assert.Equal("rh@sotrac.cm", Assert.Single(mail.To.Mailboxes).Address);
        Assert.NotNull(mail.TextBody);
        Assert.StartsWith("Bonjour\n\nMessage écrit par", mail.TextBody.ReplaceLineEndings("\n"), StringComparison.Ordinal);
        Assert.Contains("awa@mail.cm", mail.TextBody, StringComparison.Ordinal);
        Assert.Null(mail.HtmlBody);
        Assert.Single(mail.Attachments);
    }

    private Task<HttpResponseMessage> Apply(
        string access, Guid offerId, Guid? tailoredCvId, Guid? id = null, Guid? sendId = null, string channel = "email",
        string recipient = "rh@sotrac.cm", string body = "Voici mon CV.")
    {
        return Send(access, HttpMethod.Post, "/api/v1/me/applications", JsonSerializer.Serialize(new
        {
            id = id ?? Guid.CreateVersion7(),
            sendId = sendId ?? Guid.CreateVersion7(),
            offerId,
            tailoredCvId,
            channel,
            recipient,
            subject = "Candidature",
            body,
            withLetter = false,
        }));
    }

    private Task<HttpResponseMessage> FollowUp(string access, Guid id) =>
        Send(access, HttpMethod.Post, $"/api/v1/me/applications/{id}/follow-ups", JsonSerializer.Serialize(new
        {
            sendId = Guid.CreateVersion7(),
            channel = "email",
            recipient = "rh@sotrac.cm",
            subject = "Relance",
            body = "Avez-vous lu mon CV ?",
        }));

    private Task<HttpResponseMessage> Step(string access, Guid id, string step, DateTimeOffset? occursAt) =>
        Send(access, HttpMethod.Post, $"/api/v1/me/applications/{id}/steps", JsonSerializer.Serialize(new { id = Guid.CreateVersion7(), step, occursAt }));

    private Task<HttpResponseMessage> Note(string access, Guid id, int version, string note) =>
        Send(access, HttpMethod.Put, $"/api/v1/me/applications/{id}/note", JsonSerializer.Serialize(new { version, note }));

    private Task<JsonElement> List(string access) => Read(access, "/api/v1/me/applications");

    private async Task<JsonElement> Read(string access, string url)
    {
        using var response = await Send(access, HttpMethod.Get, url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Body(response);
    }

    private static async Task AssertRefused(HttpStatusCode status, string code, HttpResponseMessage response)
    {
        using (response)
        {
            Assert.Equal((status, code), (response.StatusCode, (await Body(response)).GetProperty("code").GetString()));
        }
    }

    private async Task Sql(string sql)
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().Database.ExecuteSqlRawAsync(sql, TestContext.Current.CancellationToken);
    }

    private sealed class RecordingApplicationMailer : IApplicationMailer
    {
        public List<ApplicationMail> Sent { get; } = [];

        public Exception? FailWith { get; set; }

        /// <summary>Le serveur accepte le message, puis la connexion tombe avant sa réponse.</summary>
        public bool CutAfterSending { get; set; }

        public bool WasCancellable { get; private set; }

        public Task Send(ApplicationMail mail, CancellationToken cancellationToken)
        {
            if (FailWith is not null)
            {
                throw FailWith;
            }

            WasCancellable |= cancellationToken.CanBeCanceled;
            lock (Sent)
            {
                Sent.Add(mail);
            }

            return CutAfterSending ? throw new OperationCanceledException() : Task.CompletedTask;
        }
    }

    private async Task<Guid> ReadyTailoredCv(string access)
    {
        var offerId = await ReadyOffer(access);
        var cvId = Guid.CreateVersion7();
        using var requested = await Send(access, HttpMethod.Post, "/api/v1/me/tailored-cvs",
            JsonSerializer.Serialize(new { id = cvId, offerId, language = "fr" }), $"tailor-{cvId}");
        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        Assert.Equal(1, await RunJobs());
        return cvId;
    }

    private async Task<string> SignUpWithGlobalCv(string nationalNumber = "612345678")
    {
        var access = await SignUp(nationalNumber);
        await Relay();
        using var me = await Send(access, HttpMethod.Get, "/api/v1/me");
        var userId = (await Body(me)).GetProperty("id").GetGuid();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        db.UserEmails.Add(new UserEmailRecord { UserId = userId, Email = $"{nationalNumber}@mail.cm", VerifiedAt = Start });
        db.GlobalCvs.Add(new GlobalCvRecord
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Content = CvDocumentJson.Serialize(GlobalCv),
            SchemaVersion = CvDocument.SchemaVersion,
            UpdatedAt = Start,
        });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return access;
    }

    private async Task<Guid> ReadyOffer(string access)
    {
        var offerId = Guid.CreateVersion7();
        using var submitted = await Send(access, HttpMethod.Post, "/api/v1/me/job-offers", JsonSerializer.Serialize(new { id = offerId, text = OfferText }));
        Assert.Equal(HttpStatusCode.Accepted, submitted.StatusCode);
        Assert.Equal(1, await RunJobs());
        return offerId;
    }

    private async Task<string> SignUp(string nationalNumber = "612345678")
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Request(null, HttpMethod.Post, "/api/v1/auth/otp/request",
            $$"""{"countryCode":"CM","nationalNumber":"{{nationalNumber}}","channel":"sms","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""");
        using var requested = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        var device = requested.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_device=", StringComparison.Ordinal)).Split(';')[0];

        using var verify = Request(null, HttpMethod.Post, "/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{nationalNumber}}","code":"{{_otp.Sent[^1].Code}}"}""");
        verify.Headers.Add("Cookie", device);
        using var verified = await client.SendAsync(verify, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        var access = verified.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_at=", StringComparison.Ordinal)).Split(';')[0];
        return access["cvia_at=".Length..];
    }

    private async Task Relay() =>
        await _factory.Services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);

    private Task<int> RunJobs() => _factory.Services.GetRequiredService<AiJobRunner>().RunOnce(TestContext.Current.CancellationToken);

    private async Task<int> Balance(string access)
    {
        using var credits = await Send(access, HttpMethod.Get, "/api/v1/me/credits");
        return (await Body(credits)).GetProperty("balance").GetInt32();
    }

    private async Task<HttpResponseMessage> Send(string access, HttpMethod method, string url, string? json = null, string? key = null)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Request(access, method, url, json);
        if (key is not null)
        {
            request.Headers.Add("Idempotency-Key", key);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static HttpRequestMessage Request(string? access, HttpMethod method, string url, string? json = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        request.Headers.Add("X-CvIa-Request", "1");
        if (access is not null)
        {
            request.Headers.Add("Cookie", $"cvia_at={access}");
        }

        return request;
    }

    private static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.Clone();
    }
}