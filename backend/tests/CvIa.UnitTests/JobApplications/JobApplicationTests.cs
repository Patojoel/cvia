using CvIa.Domain.JobApplications;
using CvIa.Domain.JobApplications.Errors;

namespace CvIa.UnitTests.JobApplications;

/// <summary>UC-090 à UC-092 : destinataire, message, relances, étapes, note.</summary>
public sealed class JobApplicationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(" Recrutement@Sotrac.cm ", "recrutement@sotrac.cm")]
    [InlineData("rh.douala+cv@sotrac.co.uk", "rh.douala+cv@sotrac.co.uk")]
    public void UC090_R5_an_email_goes_to_one_plain_address(string typed, string kept) =>
        Assert.Equal(kept, ApplicationRules.CheckRecipient(ApplicationChannel.Email, typed));

    [Theory]
    [InlineData("")]
    [InlineData("sotrac.cm")]
    [InlineData("rh@sotrac")]
    [InlineData("rh@sotrac.cm,autre@mail.cm")]
    [InlineData("rh@sotrac.cm autre@mail.cm")]
    [InlineData("RH <rh@sotrac.cm>")]
    [InlineData("rh@sotrac.cm\nBcc: autre@mail.cm")]
    [InlineData("\"rh,x\"@sotrac.cm")]
    public void UC090_R5_anything_else_is_refused(string typed) =>
        Assert.Throws<ApplicationRecipientInvalid>(() => ApplicationRules.CheckRecipient(ApplicationChannel.Email, typed));

    [Fact]
    public void UC090_R5_whatsapp_takes_an_international_number_or_none_and_the_site_a_public_page()
    {
        Assert.Equal("+237699000000", ApplicationRules.CheckRecipient(ApplicationChannel.WhatsApp, "+237 699 00-00-00"));
        Assert.Equal("", ApplicationRules.CheckRecipient(ApplicationChannel.WhatsApp, " "));
        Assert.Throws<ApplicationRecipientInvalid>(() => ApplicationRules.CheckRecipient(ApplicationChannel.WhatsApp, "699000000"));
        Assert.Equal("https://sotrac.cm/jobs", ApplicationRules.CheckRecipient(ApplicationChannel.Site, "https://sotrac.cm/jobs"));
        Assert.Throws<ApplicationRecipientInvalid>(() => ApplicationRules.CheckRecipient(ApplicationChannel.Site, "javascript:alert(1)"));
    }

    [Fact]
    public void UC090_an_email_needs_a_subject_on_one_line_and_a_message()
    {
        var message = ApplicationRules.CheckMessage(ApplicationChannel.Email, "Candidature\r\nBcc: autre@mail.cm", "Bonjour\0,\r\nvoici mon CV.\u202E");

        Assert.Equal("Candidature Bcc: autre@mail.cm", message.Subject);
        Assert.Equal("Bonjour,\nvoici mon CV.", message.Body);
        Assert.Throws<ApplicationMessageInvalid>(() => ApplicationRules.CheckMessage(ApplicationChannel.Email, " ", "Bonjour"));
        Assert.Throws<ApplicationMessageInvalid>(() => ApplicationRules.CheckMessage(ApplicationChannel.Email, "Objet", " \n "));
        Assert.Throws<ApplicationMessageInvalid>(() => ApplicationRules.CheckMessage(ApplicationChannel.WhatsApp, "", new string('a', 4_001)));
        Assert.Equal("", ApplicationRules.CheckMessage(ApplicationChannel.WhatsApp, "Objet", "Bonjour").Subject);
    }

    [Fact]
    public void UC090_R7_the_11th_email_of_the_day_is_refused()
    {
        ApplicationRules.CheckDailyLimit(9);
        Assert.Throws<ApplicationDailyLimit>(() => ApplicationRules.CheckDailyLimit(10));
    }

    [Fact]
    public void UC092_R1_a_follow_up_is_due_after_7_days_without_an_answer()
    {
        Assert.False(ApplicationRules.IsFollowUpDue("sent", 1, Now, Now.AddDays(6)));
        Assert.True(ApplicationRules.IsFollowUpDue("sent", 1, Now, Now.AddDays(7)));
        Assert.False(ApplicationRules.IsFollowUpDue("interview", 1, Now, Now.AddDays(7)));
        Assert.False(ApplicationRules.IsFollowUpDue("sent", 4, Now, Now.AddDays(7)));
    }

    [Fact]
    public void UC092_R3_24_hours_between_two_sends_and_3_follow_ups_at_most()
    {
        var application = Open();
        Assert.Throws<FollowUpTooSoon>(() => application.FollowUp(Send(Now.AddHours(23))));

        application.FollowUp(Send(Now.AddDays(1)));
        application.FollowUp(Send(Now.AddDays(2)));
        application.FollowUp(Send(Now.AddDays(3)));

        Assert.Throws<FollowUpLimit>(() => application.FollowUp(Send(Now.AddDays(4))));
        Assert.Equal(4, application.Sends.Count);
    }

    [Theory]
    [InlineData("refused")]
    [InlineData("accepted")]
    public void UC092_R3_no_follow_up_after_an_answer(string answer)
    {
        var application = Open();
        application.Record(Step(answer, Now.AddDays(1)));

        Assert.Throws<ApplicationClosed>(() => application.FollowUp(Send(Now.AddDays(8))));
    }

    [Fact]
    public void UC091_R2_the_last_step_wins_and_waiting_goes_back_to_sent()
    {
        var application = Open();
        Assert.Equal("sent", application.Stage);

        application.Record(ApplicationStep.Create(Guid.CreateVersion7(), "interview", Now.AddDays(5), Now.AddDays(1)));
        Assert.Equal("interview", application.Stage);
        var refused = Step("refused", Now.AddDays(6));
        application.Record(refused);
        application.Record(refused);
        Assert.Equal("refused", application.Stage);
        Assert.Equal(2, application.Steps.Count);

        application.Record(Step("waiting", Now.AddDays(7)));
        Assert.Equal("sent", application.Stage);
    }

    [Fact]
    public void UC091_R2_an_interview_has_its_date_and_the_other_steps_have_none()
    {
        var id = Guid.CreateVersion7();
        Assert.Throws<ApplicationStepInvalid>(() => ApplicationStep.Create(id, "interview", null, Now));
        Assert.Throws<ApplicationStepInvalid>(() => ApplicationStep.Create(id, "interview", Now.AddYears(3), Now));
        Assert.Throws<ApplicationStepInvalid>(() => ApplicationStep.Create(id, "refused", Now, Now));
        Assert.Throws<ApplicationStepInvalid>(() => ApplicationStep.Create(id, "sent", null, Now));
    }

    [Fact]
    public void UC090_R8_an_email_that_did_not_leave_is_withdrawn()
    {
        var application = Open();
        application.Withdraw(application.Sends[0].Id, mayHaveLeft: false);
        Assert.Empty(application.Sends);
    }

    [Fact]
    public void UC091_R4_a_note_holds_2000_characters()
    {
        var application = Open();
        application.WriteNote(" Rappeler Mme Mbarga lundi ");
        Assert.Equal("Rappeler Mme Mbarga lundi", application.Note);
        Assert.Throws<ApplicationNoteTooLong>(() => application.WriteNote(new string('a', 2_001)));
    }

    private static JobApplication Open() => JobApplication.Open(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), null, Send(Now));

    private static ApplicationSend Send(DateTimeOffset at) =>
        ApplicationSend.Create(Guid.CreateVersion7(), ApplicationChannel.Email, "rh@sotrac.cm", "Candidature", "Bonjour", at);

    private static ApplicationStep Step(string kind, DateTimeOffset at) => ApplicationStep.Create(Guid.CreateVersion7(), kind, null, at);
}