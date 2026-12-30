using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;

namespace CvIa.UnitTests.Billing;

/// <summary>
/// UC-024 et UC-025 : les crédits offerts partent en premier, ce qui en reste expire à l'échéance ; une tâche réserve ses crédits,
/// puis les débite ou les rend.
/// </summary>
public sealed class CreditLifecycleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly Guid LotId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000e1");
    private static readonly Guid EntryId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000e2");
    private static readonly Guid SecondEntryId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000e3");
    private static readonly Guid ReservationId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000f1");
    private static readonly Guid JobId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1");

    private static CreditEntry Lot(int credits = 5, Guid? id = null) =>
        new(id ?? LotId, UserId, CreditEntryKind.WelcomeBonus, credits, Now.AddDays(-90), Now);

    [Fact]
    public void UC024_R1_welcome_credits_count_as_offered()
    {
        var account = CreditAccount.Open(UserId);

        account.GrantWelcomeBonus(LotId, 5, Now);

        Assert.Equal(5, account.Offered);
    }

    [Fact]
    public void UC024_R2_untouched_offered_credits_all_expire_at_their_due_date()
    {
        var account = CreditAccount.Restore(UserId, available: 35, version: 3, offered: 5);

        var expired = account.ExpireWelcomeBonus(EntryId, Lot(), laterLotsCredits: 0, Now);

        Assert.Equal(5, expired);
        Assert.Equal(30, account.Available);
        Assert.Equal(0, account.Offered);
        Assert.Equal(new CreditEntry(EntryId, UserId, CreditEntryKind.Expiry, -5, Now, ExpiresAt: null, SourceId: LotId), Assert.Single(account.NewEntries));
    }

    [Fact]
    public void UC024_R3_only_what_is_left_of_the_lot_expires_offered_credits_having_been_spent_first()
    {
        var account = CreditAccount.Restore(UserId, available: 32, version: 3, offered: 2);

        var expired = account.ExpireWelcomeBonus(EntryId, Lot(), laterLotsCredits: 0, Now);

        Assert.Equal(2, expired);
        Assert.Equal(30, account.Available);
    }

    [Fact]
    public void UC024_R3_a_fully_spent_lot_expires_nothing_but_is_marked_done()
    {
        var account = CreditAccount.Restore(UserId, available: 30, version: 3, offered: 0);

        var expired = account.ExpireWelcomeBonus(EntryId, Lot(), laterLotsCredits: 0, Now);

        Assert.Equal(0, expired);
        Assert.Equal(30, account.Available);
        Assert.Equal(0, Assert.Single(account.NewEntries).Amount);
    }

    [Fact]
    public void UC024_R4_a_later_lot_keeps_its_credits_the_earliest_one_being_spent_first()
    {
        var account = CreditAccount.Restore(UserId, available: 8, version: 3, offered: 8);

        var expired = account.ExpireWelcomeBonus(EntryId, Lot(5), laterLotsCredits: 5, Now);

        Assert.Equal(3, expired);
        Assert.Equal(5, account.Offered);
    }

    [Fact]
    public void UC024_a_lot_not_yet_due_does_not_expire()
    {
        var account = CreditAccount.Restore(UserId, available: 5, version: 3, offered: 5);

        Assert.Throws<InvalidOperationException>(() => account.ExpireWelcomeBonus(EntryId, Lot(), 0, Now.AddSeconds(-1)));
    }

    [Fact]
    public void UC025_R1_a_reservation_takes_the_credits_at_once_offered_ones_first()
    {
        var account = CreditAccount.Restore(UserId, available: 35, version: 3, offered: 5);

        var reservation = account.Reserve(ReservationId, EntryId, JobId, 8, Now);

        Assert.Equal(27, account.Available);
        Assert.Equal(0, account.Offered);
        Assert.Equal(new CreditReservation(ReservationId, UserId, JobId, 8, 5, Now, Completion: null), reservation);
        Assert.Equal(reservation, Assert.Single(account.NewReservations));
        Assert.Equal(new CreditEntry(EntryId, UserId, CreditEntryKind.Debit, -8, Now, ExpiresAt: null, SourceId: ReservationId), Assert.Single(account.NewEntries));
    }

    [Fact]
    public void UC025_R2_a_reservation_beyond_the_balance_is_refused_and_takes_nothing()
    {
        var account = CreditAccount.Restore(UserId, available: 3, version: 3, offered: 3);

        var error = Assert.Throws<InsufficientCredits>(() => account.Reserve(ReservationId, EntryId, JobId, 4, Now));

        Assert.Equal("INSUFFICIENT_CREDITS", error.Code);
        Assert.Equal(3, account.Available);
        Assert.Empty(account.NewEntries);
    }

    [Fact]
    public void UC025_R3_a_success_debits_the_reservation_without_touching_the_balance_again()
    {
        var account = CreditAccount.Restore(UserId, available: 27, version: 4, offered: 0);

        var debited = account.Debit(Reserved(), Now.AddMinutes(1));

        Assert.True(debited);
        Assert.Equal(27, account.Available);
        Assert.Empty(account.NewEntries);
        Assert.Equal(new CreditReservationCompletion(CreditReservationOutcome.Debited, Now.AddMinutes(1)), Assert.Single(account.CompletedReservations).Completion);
    }

    /// <summary>Huit crédits réservés, dont cinq offerts : ceux-ci sont dépensés d'abord, ce qui revient est donc pris sur les crédits achetés.</summary>
    [Theory]
    [InlineData(6, 29, 0)]
    [InlineData(3, 32, 2)]
    [InlineData(1, 34, 4)]
    public void UC112_R2_a_success_for_less_debits_its_price_and_gives_the_rest_back(int price, int available, int offered)
    {
        var account = CreditAccount.Restore(UserId, available: 27, version: 4, offered: 0);

        Assert.True(account.Debit(Reserved(), price, EntryId, SecondEntryId, offeredCapacity: 5, Now.AddMinutes(1)));

        Assert.Equal((available, offered), (account.Available, account.Offered));
        Assert.Equal(
            new CreditEntry(EntryId, UserId, CreditEntryKind.Refund, 8 - price, Now.AddMinutes(1), ExpiresAt: null, SourceId: ReservationId),
            Assert.Single(account.NewEntries));
        Assert.Equal(CreditReservationOutcome.Debited, Assert.Single(account.CompletedReservations).Completion!.Outcome);
    }

    [Fact]
    public void UC112_R2_offered_credits_that_come_back_after_their_due_date_expire()
    {
        var account = CreditAccount.Restore(UserId, available: 27, version: 4, offered: 0);

        account.Debit(Reserved(), price: 3, EntryId, SecondEntryId, offeredCapacity: 0, Now.AddMinutes(1));

        Assert.Equal((30, 0), (account.Available, account.Offered));
        Assert.Equal([(CreditEntryKind.Refund, 5), (CreditEntryKind.Expiry, -2)], account.NewEntries.Select(e => (e.Kind, e.Amount)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void UC112_R2_a_final_price_stays_between_one_credit_and_the_reserved_ones(int price)
    {
        var account = CreditAccount.Restore(UserId, available: 27, version: 4, offered: 0);

        Assert.Throws<ArgumentOutOfRangeException>(() => account.Debit(Reserved(), price, EntryId, SecondEntryId, offeredCapacity: 5, Now));
        Assert.Empty(account.NewEntries);
    }

    [Fact]
    public void UC112_R2_the_full_price_gives_nothing_back()
    {
        var account = CreditAccount.Restore(UserId, available: 27, version: 4, offered: 0);

        Assert.True(account.Debit(Reserved(), price: 8, EntryId, SecondEntryId, offeredCapacity: 5, Now));

        Assert.Equal(27, account.Available);
        Assert.Empty(account.NewEntries);
    }

    [Fact]
    public void UC025_R4_a_failure_gives_the_credits_back_and_the_offered_part_stays_offered()
    {
        var account = CreditAccount.Restore(UserId, available: 27, version: 4, offered: 0);

        var refunded = account.Refund(Reserved(), EntryId, SecondEntryId, offeredCapacity: 5, Now.AddMinutes(1));

        Assert.True(refunded);
        Assert.Equal(35, account.Available);
        Assert.Equal(5, account.Offered);
        Assert.Equal(
            new CreditEntry(EntryId, UserId, CreditEntryKind.Refund, 8, Now.AddMinutes(1), ExpiresAt: null, SourceId: ReservationId),
            Assert.Single(account.NewEntries));
    }

    [Fact]
    public void UC025_R5_offered_credits_whose_lot_expired_meanwhile_expire_on_refund()
    {
        var account = CreditAccount.Restore(UserId, available: 27, version: 4, offered: 0);

        account.Refund(Reserved(), EntryId, SecondEntryId, offeredCapacity: 0, Now.AddMinutes(1));

        Assert.Equal(30, account.Available);
        Assert.Equal(0, account.Offered);
        Assert.Collection(
            account.NewEntries,
            refund => Assert.Equal(8, refund.Amount),
            expiry => Assert.Equal(new CreditEntry(SecondEntryId, UserId, CreditEntryKind.Expiry, -5, Now.AddMinutes(1), null, ReservationId), expiry));
    }

    [Fact]
    public void UC025_R6_a_reservation_ends_once_the_same_ending_twice_is_a_no_op()
    {
        var account = CreditAccount.Restore(UserId, available: 27, version: 4, offered: 0);
        var debited = Reserved() with { Completion = new CreditReservationCompletion(CreditReservationOutcome.Debited, Now) };

        Assert.False(account.Debit(debited, Now.AddMinutes(1)));
        Assert.Throws<CreditReservationAlreadyCompleted>(() => account.Refund(debited, EntryId, SecondEntryId, 5, Now.AddMinutes(1)));
        Assert.Equal(27, account.Available);
        Assert.Empty(account.NewEntries);
    }

    [Fact]
    public void UC025_a_reservation_of_another_account_is_refused()
    {
        var account = CreditAccount.Restore(Guid.CreateVersion7(), available: 27, version: 4, offered: 0);

        Assert.Throws<InvalidOperationException>(() => account.Debit(Reserved(), Now));
    }

    private static CreditReservation Reserved() => new(ReservationId, UserId, JobId, 8, 5, Now, Completion: null);

    [Fact]
    public void UC106_a_referral_bonus_is_offered_and_expires_like_the_welcome_bonus()
    {
        var account = CreditAccount.Open(UserId);
        account.GrantReferralBonus(LotId, 5, Guid.CreateVersion7(), Now.AddDays(-90));
        var lot = Assert.Single(account.NewEntries);

        Assert.Equal((CreditEntryKind.ReferralBonus, 5, (DateTimeOffset?)Now), (lot.Kind, account.Offered, lot.ExpiresAt));
        Assert.Equal(5, account.ExpireWelcomeBonus(EntryId, lot, laterLotsCredits: 0, Now));
        Assert.Equal((0, 0), (account.Available, account.Offered));
    }
}