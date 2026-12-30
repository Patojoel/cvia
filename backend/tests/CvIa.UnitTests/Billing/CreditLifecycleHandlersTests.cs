using CvIa.Application.Billing.Commands.DebitReservedCredits;
using CvIa.Application.Billing.Commands.ExpireWelcomeBonus;
using CvIa.Application.Billing.Commands.RefundReservedCredits;
using CvIa.Application.Billing.Commands.ReserveCredits;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-024 et UC-025, par les commandes : la tâche d'expiration, puis réserver, débiter, rendre.</summary>
public sealed class CreditLifecycleHandlersTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a1");
    private static readonly Guid FirstLot = Guid.Parse("0193d5a0-0000-7000-8000-0000000000e1");
    private static readonly Guid SecondLot = Guid.Parse("0193d5a0-0000-7000-8000-0000000000e2");
    private static readonly Guid JobId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000d1");

    private readonly InMemoryCreditAccountRepository _accounts = new();
    private readonly FakeTimeProvider _time = new(Now);
    private readonly SequentialIdGenerator _ids = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private void GrantLot(Guid id, int credits, DateTimeOffset expiresAt) =>
        _accounts.SeedEntry(new CreditEntry(id, UserId, CreditEntryKind.WelcomeBonus, credits, expiresAt.AddDays(-90), expiresAt));

    [Fact]
    public async Task UC024_S1_the_due_lot_loses_what_is_left_and_a_second_run_changes_nothing()
    {
        _accounts.Seed(UserId, available: 7, offered: 2);
        GrantLot(FirstLot, 5, Now);

        var first = await Expire(FirstLot);
        var second = await Expire(FirstLot);

        Assert.Equal(new ExpireWelcomeBonusResponse(FirstLot, true, 2), first);
        Assert.Equal(new ExpireWelcomeBonusResponse(FirstLot, false, 0), second);
        Assert.Equal(5, _accounts.BalanceOf(UserId));
        Assert.Single(_accounts.Entries, e => e.Kind == CreditEntryKind.Expiry);
    }

    [Fact]
    public async Task UC112_R2_a_task_done_for_less_gives_the_rest_back_once()
    {
        _accounts.Seed(UserId, available: 5, offered: 5);
        GrantLot(FirstLot, 5, Now.AddDays(1));
        var reserved = await Handle(new ReserveCreditsHandler(_accounts, _ids, _time), new ReserveCreditsCommand(UserId, JobId, 5));

        var command = new DebitReservedCreditsCommand(UserId, reserved.ReservationId, Price: 3);
        var first = await Handle(new DebitReservedCreditsHandler(_accounts, _ids, _time), command);
        var again = await Handle(new DebitReservedCreditsHandler(_accounts, _ids, _time), command);

        Assert.Equal((true, false), (first.IsDebited, again.IsDebited));
        Assert.Equal(2, _accounts.BalanceOf(UserId));
        Assert.Equal(2, Assert.Single(_accounts.Entries, e => e.Kind == CreditEntryKind.Refund).Amount);
    }

    [Fact]
    public async Task UC024_S2_a_lot_not_yet_due_is_left_alone()
    {
        _accounts.Seed(UserId, available: 5, offered: 5);
        GrantLot(FirstLot, 5, Now.AddMinutes(1));

        var response = await Expire(FirstLot);

        Assert.False(response.IsProcessed);
        Assert.Equal(5, _accounts.BalanceOf(UserId));
    }

    [Fact]
    public async Task UC024_S3_a_later_lot_keeps_its_credits()
    {
        _accounts.Seed(UserId, available: 8, offered: 8);
        GrantLot(FirstLot, 5, Now);
        GrantLot(SecondLot, 5, Now.AddDays(30));

        var response = await Expire(FirstLot);

        Assert.Equal(3, response.ExpiredCredits);
        Assert.Equal(5, _accounts.OfferedOf(UserId));
    }

    [Fact]
    public async Task UC025_S1_a_task_reserves_once_even_when_asked_twice()
    {
        _accounts.Seed(UserId, available: 10, offered: 5);

        var first = await Reserve(4);
        var again = await Reserve(4);

        Assert.Equal(first.ReservationId, again.ReservationId);
        Assert.Equal(6, _accounts.BalanceOf(UserId));
        Assert.Equal(1, _accounts.OfferedOf(UserId));
        Assert.Single(_accounts.Reservations);
    }

    [Fact]
    public async Task UC025_S2_an_account_without_credits_cannot_reserve()
    {
        await Assert.ThrowsAsync<InsufficientCredits>(() => Reserve(1));

        _accounts.Seed(UserId, available: 2);
        await Assert.ThrowsAsync<InsufficientCredits>(() => Reserve(3));
        Assert.Empty(_accounts.Reservations);
    }

    [Fact]
    public async Task UC025_S3_a_success_debits_once()
    {
        _accounts.Seed(UserId, available: 10);
        var reserved = await Reserve(4);

        var first = await Handle(new DebitReservedCreditsHandler(_accounts, _ids, _time), new DebitReservedCreditsCommand(UserId, reserved.ReservationId));
        var again = await Handle(new DebitReservedCreditsHandler(_accounts, _ids, _time), new DebitReservedCreditsCommand(UserId, reserved.ReservationId));

        Assert.True(first.IsDebited);
        Assert.False(again.IsDebited);
        Assert.Equal(6, _accounts.BalanceOf(UserId));
        Assert.Equal(CreditReservationOutcome.Debited, Assert.Single(_accounts.Reservations).Completion?.Outcome);
    }

    [Fact]
    public async Task UC025_S4_a_failure_gives_back_the_credits_and_offered_ones_stay_offered_while_their_lot_is_valid()
    {
        _accounts.Seed(UserId, available: 10, offered: 5);
        GrantLot(FirstLot, 5, Now.AddDays(10));
        var reserved = await Reserve(8);

        var refund = await Refund(reserved.ReservationId);

        Assert.True(refund.IsRefunded);
        Assert.Equal(10, refund.Balance);
        Assert.Equal(5, _accounts.OfferedOf(UserId));
    }

    [Fact]
    public async Task UC025_S5_offered_credits_whose_lot_expired_during_the_task_expire_on_refund()
    {
        _accounts.Seed(UserId, available: 10, offered: 5);
        GrantLot(FirstLot, 5, Now.AddMinutes(1));
        var reserved = await Reserve(8);
        _time.Advance(TimeSpan.FromMinutes(2));

        var refund = await Refund(reserved.ReservationId);

        Assert.Equal(5, refund.Balance);
        Assert.Equal(0, _accounts.OfferedOf(UserId));
    }

    [Fact]
    public async Task UC025_S6_a_debited_reservation_cannot_be_refunded()
    {
        _accounts.Seed(UserId, available: 10);
        var reserved = await Reserve(4);
        await Handle(new DebitReservedCreditsHandler(_accounts, _ids, _time), new DebitReservedCreditsCommand(UserId, reserved.ReservationId));

        await Assert.ThrowsAsync<CreditReservationAlreadyCompleted>(() => Refund(reserved.ReservationId));
        Assert.Equal(6, _accounts.BalanceOf(UserId));
    }

    [Fact]
    public async Task UC025_S7_the_reservation_of_another_account_is_not_found()
    {
        _accounts.Seed(UserId, available: 10);
        var reserved = await Reserve(4);
        var other = Guid.CreateVersion7();
        _accounts.Seed(other, available: 10);

        await Assert.ThrowsAsync<CreditReservationNotFound>(() =>
            Handle(new RefundReservedCreditsHandler(_accounts, _ids, _time), new RefundReservedCreditsCommand(other, reserved.ReservationId)));
        Assert.Equal(10, _accounts.BalanceOf(other));
    }

    private Task<ExpireWelcomeBonusResponse> Expire(Guid lotId) =>
        Handle(new ExpireWelcomeBonusHandler(_accounts, _ids, _time), new ExpireWelcomeBonusCommand(UserId, lotId));

    private Task<ReserveCreditsResponse> Reserve(int credits) =>
        Handle(new ReserveCreditsHandler(_accounts, _ids, _time), new ReserveCreditsCommand(UserId, JobId, credits));

    private Task<RefundReservedCreditsResponse> Refund(Guid reservationId) =>
        Handle(new RefundReservedCreditsHandler(_accounts, _ids, _time), new RefundReservedCreditsCommand(UserId, reservationId));

    private static Task<TResponse> Handle<TCommand, TResponse>(Application.Shared.ICommandHandler<TCommand, TResponse> handler, TCommand command)
        where TCommand : Application.Shared.ICommand<TResponse> =>
        handler.Handle(command, Ct);
}