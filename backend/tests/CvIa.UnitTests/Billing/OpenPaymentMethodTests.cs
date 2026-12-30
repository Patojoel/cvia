using CvIa.Application.Billing.Commands.SavePaymentMethodOpen;
using CvIa.Application.Billing.Commands.SetPaymentMethodOpen;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Billing;

/// <summary>UC-115 R1 : un opérateur ne s'ouvre que si l'agrégateur l'a activé.</summary>
public sealed class OpenPaymentMethodTests
{
    private static readonly Guid AdminId = Guid.Parse("0193d5a0-0000-7000-8000-0000000000a9");

    private readonly OneCountry _countries = new(BillingCountry.Restore(
        "CI", "XOF", 5, featuredPackId: null, [],
        [
            new PaymentMethodSetting(PaymentMethod.OrangeMoney, "notchpay", 1, IsOpen: true),
            new PaymentMethodSetting(PaymentMethod.Wave, "notchpay", 2, IsOpen: false),
            new PaymentMethodSetting(PaymentMethod.MoovMoney, "unplugged", 3, IsOpen: false),
        ],
        version: 0));

    private readonly RecordingPaymentProvider _provider = new("notchpay");

    [Fact]
    public async Task R1_an_activated_operator_opens()
    {
        _provider.Activated.Add("CI:wave");

        Assert.True((await Set(PaymentMethod.Wave, isOpen: true)).IsChanged);
        Assert.True(IsOpen(PaymentMethod.Wave));
    }

    [Theory]
    [InlineData(PaymentMethod.Wave)]
    [InlineData(PaymentMethod.MoovMoney)]
    public async Task R1_an_operator_not_activated_or_without_provider_stays_closed(PaymentMethod method)
    {
        await Assert.ThrowsAsync<PaymentMethodNotActivated>(() => Set(method, isOpen: true));

        Assert.False(IsOpen(method));
    }

    [Fact]
    public async Task R1_when_the_provider_does_not_answer_nothing_opens()
    {
        _provider.IsDown = true;

        await Assert.ThrowsAsync<PaymentUnavailable>(() => Set(PaymentMethod.Wave, isOpen: true));
        Assert.False(IsOpen(PaymentMethod.Wave));
    }

    [Fact]
    public async Task Closing_or_opening_what_is_already_open_never_asks_the_provider()
    {
        _provider.IsDown = true;

        Assert.False((await Set(PaymentMethod.OrangeMoney, isOpen: true)).IsChanged);
        Assert.True((await Set(PaymentMethod.OrangeMoney, isOpen: false)).IsChanged);
        Assert.Equal(0, _provider.ActivationChecks);
    }

    [Fact]
    public async Task An_operator_unknown_in_the_country_is_not_found() =>
        await Assert.ThrowsAsync<PaymentMethodNotFound>(() => Set(PaymentMethod.FreeMoney, isOpen: true));

    [Theory]
    [InlineData(PaymentMethod.MtnMomo, "mtn_momo")]
    [InlineData(PaymentMethod.OrangeMoney, "orange_money")]
    [InlineData(PaymentMethod.MoovMoney, "moov_money")]
    [InlineData(PaymentMethod.Wave, "wave")]
    [InlineData(PaymentMethod.FreeMoney, "free_money")]
    public void The_code_of_an_operator_reads_back(PaymentMethod method, string code)
    {
        Assert.Equal(code, PaymentMethodCodes.Of(method));
        Assert.True(PaymentMethodCodes.TryParse(code, out var read));
        Assert.Equal(method, read);
        Assert.False(PaymentMethodCodes.TryParse(code + "x", out _));
        Assert.Equal(Enum.GetValues<PaymentMethod>().Length, PaymentMethodCodes.All.Count);
    }

    private bool IsOpen(PaymentMethod method) => _countries.Country.Methods.Single(m => m.Method == method).IsOpen;

    private Task<SetPaymentMethodOpenResponse> Set(PaymentMethod method, bool isOpen)
    {
        var dispatcher = new HandlersCommandDispatcher()
            .Register(new SavePaymentMethodOpenHandler(_countries, new FakeTimeProvider(new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero))));
        return new SetPaymentMethodOpenHandler(dispatcher, _countries, _provider).Handle(
            new SetPaymentMethodOpenCommand(AdminId, "CI", method, isOpen, ConfirmCloseTopUp: true, Version: 0), TestContext.Current.CancellationToken);
    }

    private sealed class OneCountry(BillingCountry country) : IBillingCountryRepository
    {
        public BillingCountry Country => country;

        public Task<BillingCountry> Get(string countryCode, CancellationToken cancellationToken) => Task.FromResult(country);

        public Task Save(BillingCountry saved, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}