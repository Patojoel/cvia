using CvIa.Application.Billing.Commands.AdjustCredits;
using CvIa.Application.Billing.Commands.ExpireWelcomeBonus;
using CvIa.Application.Identity.Queries.GetAccountAccess;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;
using CvIa.Domain.Identity.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-076 : un admin corrige le solde d'un compte.</summary>
public sealed class CreditAdjustmentTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 14, 0, 0, TimeSpan.Zero);
    private static readonly Guid AdminId = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");

    private readonly InMemoryCreditAccountRepository _accounts = new();
    private readonly InMemoryPaymentRepository _payments = new();
    private readonly RecordingQueryDispatcher _queries = new();
    private readonly FakeTimeProvider _time = new(Now);
    private readonly SequentialIdGenerator _ids = new();
    private bool _exists = true;
    private bool _beingDeleted;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task R1_a_correction_is_a_new_line_and_the_balance_follows()
    {
        _accounts.Seed(UserId, available: 5);

        var response = await Adjust(3);

        Assert.Equal(8, response.Available);
        var entry = Assert.Single(_accounts.Entries);
        Assert.Equal((response.EntryId, CreditEntryKind.Adjustment, 3, (DateTimeOffset?)null), (entry.Id, entry.Kind, entry.Amount, entry.ExpiresAt));
        var adjustment = Assert.Single(_accounts.Adjustments);
        Assert.Equal((AdminId, CreditAdjustmentReason.ErrorReversal, "key-1"), (adjustment.AdminId, adjustment.Reason, adjustment.IdempotencyKey));
    }

    [Fact]
    public async Task RC3_the_correction_is_announced_for_the_journal_with_its_values_and_its_comment()
    {
        _accounts.Seed(UserId, available: 5);

        await Adjust(3);

        var fact = Assert.IsType<CreditsAdjusted>(Assert.Single(_accounts.Events));
        Assert.Equal(("credits.adjusted", UserId.ToString(), (Guid?)AdminId), (fact.Action, fact.TargetId, fact.ActorId));
        Assert.Equal("Tâche non rendue hier", fact.Reason);
        Assert.Equal(
            [("amount", null, "3"), ("reason", null, "error_reversal"), ("available", "5", "8")],
            fact.Changes.Select(c => (c.Field, c.Before, c.After)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    [InlineData(-101)]
    public async Task R4_a_correction_of_nothing_or_of_more_than_100_credits_is_refused(int amount)
    {
        _accounts.Seed(UserId, available: 200);

        await Assert.ThrowsAsync<CreditAdjustmentOutOfRange>(() => Adjust(amount));

        Assert.Empty(_accounts.Entries);
    }

    [Theory]
    [InlineData(100, 300)]
    [InlineData(-100, 100)]
    public async Task R4_100_credits_can_be_added_or_removed(int amount, int expected)
    {
        _accounts.Seed(UserId, available: 200);

        Assert.Equal(expected, (await Adjust(amount)).Available);
    }

    [Fact]
    public async Task R3_a_removal_never_makes_the_balance_negative_and_leaves_reserved_credits_alone()
    {
        // 5 crédits dont 3 déjà réservés par une tâche : 2 disponibles.
        _accounts.Seed(UserId, available: 2);

        await Assert.ThrowsAsync<InsufficientCredits>(() => Adjust(-3));
        Assert.Empty(_accounts.Entries);

        Assert.Equal(0, (await Adjust(-2)).Available);
    }

    [Fact]
    public async Task R3_an_account_without_any_movement_cannot_lose_credits_but_can_receive_some()
    {
        await Assert.ThrowsAsync<InsufficientCredits>(() => Adjust(-1));

        Assert.Equal(2, (await Adjust(2)).Available);
    }

    [Theory]
    [InlineData(-4, 6, 6)]
    [InlineData(-6, 4, 4)]
    public async Task A_removal_takes_bought_credits_first(int amount, int expectedAvailable, int expectedOffered)
    {
        // 10 crédits : 4 achetés et 6 offerts.
        _accounts.Seed(UserId, available: 10, offered: 6);

        var response = await Adjust(amount);

        Assert.Equal((expectedAvailable, expectedOffered), (response.Available, response.Offered));
    }

    [Fact]
    public async Task R5_a_commercial_gesture_is_offered_and_expires_in_90_days()
    {
        var response = await Adjust(5, CreditAdjustmentReason.CommercialGesture);

        Assert.Equal((5, 5), (response.Available, response.Offered));
        Assert.Equal(Now.AddDays(90), Assert.Single(_accounts.Entries).ExpiresAt);
    }

    [Theory]
    [InlineData(CreditAdjustmentReason.TaskRefund)]
    [InlineData(CreditAdjustmentReason.UncreditedPayment)]
    [InlineData(CreditAdjustmentReason.ErrorReversal)]
    public async Task R5_the_other_corrections_never_expire(CreditAdjustmentReason reason)
    {
        var response = await Adjust(5, reason, source: SourceOf(reason));

        Assert.Equal(0, response.Offered);
        Assert.Null(Assert.Single(_accounts.Entries).ExpiresAt);
    }

    [Fact]
    public async Task S5_the_gesture_expires_like_the_welcome_credits()
    {
        var gesture = await Adjust(5, CreditAdjustmentReason.CommercialGesture);
        _time.Advance(TimeSpan.FromDays(90));

        var expired = await new ExpireWelcomeBonusHandler(_accounts, _ids, _time)
            .Handle(new ExpireWelcomeBonusCommand(UserId, gesture.EntryId), Ct);

        Assert.Equal(5, expired.ExpiredCredits);
        Assert.Equal(0, _accounts.BalanceOf(UserId));
    }

    [Fact]
    public async Task R6_an_admin_does_not_correct_his_own_balance()
    {
        await Assert.ThrowsAsync<CreditAdjustmentOwnAccount>(() => Adjust(1, account: AdminId));

        Assert.Empty(_accounts.Entries);
    }

    [Fact]
    public async Task R7_an_account_being_deleted_is_not_corrected()
    {
        _beingDeleted = true;

        await Assert.ThrowsAsync<AccountDeletionPending>(() => Adjust(1));

        Assert.Empty(_accounts.Entries);
    }

    [Fact]
    public async Task An_unknown_account_is_refused()
    {
        _exists = false;

        await Assert.ThrowsAsync<AccountNotFound>(() => Adjust(1));
    }

    [Theory]
    [InlineData("Payé par le 699000000")]
    [InlineData("Appel du +237 6 99 00 00 00")]
    [InlineData("Référence 12.345.678 reçue")]
    [InlineData("Appel du (699) 00 00 00")]
    [InlineData("Appel du 699/00/00/00")]
    [InlineData("Appel du 699–000–000")]
    [InlineData("awa@exemple.test a payé")]
    public async Task A_comment_that_carries_a_number_is_refused(string comment)
    {
        await Assert.ThrowsAsync<CreditAdjustmentCommentPersonalData>(() => Adjust(1, comment: comment));

        Assert.Empty(_accounts.Entries);
    }

    [Fact]
    public async Task A_comment_with_a_short_number_is_accepted()
    {
        Assert.Equal(1, (await Adjust(1, comment: "Paiement de 2500 FCFA, ticket 1234567")).Available);
    }

    [Fact]
    public async Task S8_the_same_key_sent_again_corrects_only_once()
    {
        _accounts.Seed(UserId, available: 5);
        var first = await Adjust(3);

        var again = await Adjust(3);

        Assert.Equal(first, again);
        Assert.Equal(8, _accounts.BalanceOf(UserId));
        Assert.Single(_accounts.Entries);
        Assert.Single(_accounts.Events);
    }

    [Fact]
    public async Task S8_the_same_key_for_another_request_is_refused()
    {
        _accounts.Seed(UserId, available: 5);
        await Adjust(3);

        await Assert.ThrowsAsync<IdempotencyKeyReused>(() => Adjust(4));

        Assert.Single(_accounts.Entries);
    }

    [Theory]
    [InlineData(CreditAdjustmentReason.TaskRefund)]
    [InlineData(CreditAdjustmentReason.UncreditedPayment)]
    public async Task R9_what_was_lost_is_given_back_once_for_its_task_or_its_payment(CreditAdjustmentReason reason)
    {
        var source = SourceOf(reason);

        await Assert.ThrowsAsync<CreditAdjustmentSourceInvalid>(() => Adjust(5, reason));
        await Assert.ThrowsAsync<CreditAdjustmentSourceInvalid>(() => Adjust(5, reason, source: Guid.CreateVersion7()));
        await Assert.ThrowsAsync<CreditAdjustmentSourceInvalid>(() => Adjust(6, reason, source: source));
        await Assert.ThrowsAsync<CreditAdjustmentSourceInvalid>(() => Adjust(-1, reason, source: source));

        Assert.Equal(5, (await Adjust(5, reason, source: source)).Available);
        // Le grand livre refuse une seconde ligne de la même cause (index unique, testé en intégration).
        Assert.Equal(source, Assert.Single(_accounts.Entries).SourceId);
    }

    [Fact]
    public async Task UC112_R2_a_task_paid_in_part_gives_back_only_what_was_paid()
    {
        var jobId = Guid.CreateVersion7();
        var reservation = new CreditReservation(
            Guid.CreateVersion7(), UserId, jobId, Credits: 5, OfferedCredits: 0, Now, new CreditReservationCompletion(CreditReservationOutcome.Debited, Now));
        _accounts.SeedReservation(reservation);
        _accounts.SeedEntry(new CreditEntry(Guid.CreateVersion7(), UserId, CreditEntryKind.Refund, 4, Now, ExpiresAt: null, reservation.Id));

        await Assert.ThrowsAsync<CreditAdjustmentSourceInvalid>(() => Adjust(2, CreditAdjustmentReason.TaskRefund, source: jobId));
        await Adjust(1, CreditAdjustmentReason.TaskRefund, source: jobId);
    }

    [Fact]
    public async Task R9_a_running_or_refunded_task_and_a_credited_payment_settle_alone()
    {
        var running = TaskOfFive(completion: null);
        var refunded = TaskOfFive(new CreditReservationCompletion(CreditReservationOutcome.Refunded, Now));
        var paid = SourceOf(CreditAdjustmentReason.UncreditedPayment);
        _accounts.SeedEntry(new CreditEntry(Guid.CreateVersion7(), UserId, CreditEntryKind.Purchase, 5, Now, ExpiresAt: null, paid));

        await Assert.ThrowsAsync<CreditAdjustmentSourceInvalid>(() => Adjust(5, CreditAdjustmentReason.TaskRefund, source: running));
        await Assert.ThrowsAsync<CreditAdjustmentSourceInvalid>(() => Adjust(5, CreditAdjustmentReason.TaskRefund, source: refunded));
        await Assert.ThrowsAsync<CreditAdjustmentSourceInvalid>(() => Adjust(5, CreditAdjustmentReason.UncreditedPayment, source: paid));
        await Assert.ThrowsAsync<CreditAdjustmentSourceInvalid>(() => Adjust(5, CreditAdjustmentReason.CommercialGesture, source: paid));
    }

    [Fact]
    public async Task R10_an_admin_adds_500_credits_a_day_at_most()
    {
        for (var i = 0; i < 5; i++)
        {
            await Adjust(100, key: $"key-{i}");
        }

        await Assert.ThrowsAsync<CreditAdjustmentDailyLimit>(() => Adjust(1, key: "key-more"));
        // Retirer reste possible, et le lendemain le plafond repart.
        await Adjust(-1, key: "key-less");
        _time.Advance(TimeSpan.FromDays(1) + TimeSpan.FromSeconds(1));
        await Adjust(1, key: "key-tomorrow");
    }

    /// <summary>Une tâche débitée ou un paiement sans réponse, de 5 crédits ; rien pour les autres motifs.</summary>
    private Guid? SourceOf(CreditAdjustmentReason reason) => reason switch
    {
        CreditAdjustmentReason.TaskRefund => TaskOfFive(new CreditReservationCompletion(CreditReservationOutcome.Debited, Now)),
        CreditAdjustmentReason.UncreditedPayment => PaymentOfFive(),
        _ => null,
    };

    private Guid PaymentOfFive()
    {
        var id = Guid.CreateVersion7();
        _payments.Seed(new PaymentSnapshot(
            id, Guid.CreateVersion7(), UserId, new PaymentPack(Guid.CreateVersion7(), 5, 500, "XAF"), PaymentMethod.MtnMomo, "simulator", "key",
            ProviderRef: null, Now, Settlement: null, Version: 0));
        return id;
    }

    private Guid TaskOfFive(CreditReservationCompletion? completion)
    {
        var id = Guid.CreateVersion7();
        _accounts.SeedReservation(new CreditReservation(Guid.CreateVersion7(), UserId, id, Credits: 5, OfferedCredits: 0, Now, completion));
        return id;
    }

    private Task<AdjustCreditsResponse> Adjust(
        int amount,
        CreditAdjustmentReason reason = CreditAdjustmentReason.ErrorReversal,
        Guid? account = null,
        string comment = "Tâche non rendue hier",
        string key = "key-1",
        Guid? source = null)
    {
        _queries.Answer = _ => new AccountAccessReadModel(_exists, _beingDeleted, IsAdmin: false);
        return new AdjustCreditsHandler(_queries, _accounts, _payments, _ids, _time)
            .Handle(new AdjustCreditsCommand(AdminId, account ?? UserId, key, amount, reason, source, comment), Ct);
    }
}