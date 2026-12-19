using Core.SharedKernel;
using Core.SharedKernel.Ids;

namespace Core.UnitTests.SharedKernel;

public sealed class SharedKernelPrimitiveTests
{
    [Fact]
    public void MoneyStoresRialsAndSupportsArithmetic()
    {
        var opening = Money.FromRials(1_250.50m);
        var movement = new Money(249.50m);

        Assert.Equal(1_500m, (opening + movement).Rials);
        Assert.Equal(1_001m, (opening - movement).Rials);
        Assert.Equal(2_501m, (opening * 2m).Rials);
        Assert.Equal(625.25m, (opening / 2m).Rials);
    }

    [Fact]
    public void MoneyCanRepresentSignedAmountsWithoutDomainPolicy()
    {
        Assert.Equal(-500m, (-Money.FromRials(500m)).Rials);
    }

    [Fact]
    public void DomainExceptionPreservesUniqueCodeAndPersianMessage()
    {
        var exception = new TestDomainException("TEST_RULE", "پیام خطای دامنه");

        Assert.Equal("TEST_RULE", exception.Code);
        Assert.Equal("پیام خطای دامنه", exception.Message);
    }

    [Fact]
    public void BoundaryIdsAreStronglyTypedAndCanGenerateValues()
    {
        var partyId = PartyId.New();
        var accountId = LedgerAccountId.New();
        var bankId = BankAccountId.New();
        var cashBoxId = CashBoxId.New();
        var posId = PosTerminalId.New();
        var gatewayId = PaymentGatewayId.New();

        Assert.NotEqual(Guid.Empty, partyId.Value);
        Assert.NotEqual(Guid.Empty, accountId.Value);
        Assert.NotEqual(Guid.Empty, bankId.Value);
        Assert.NotEqual(Guid.Empty, cashBoxId.Value);
        Assert.NotEqual(Guid.Empty, posId.Value);
        Assert.NotEqual(Guid.Empty, gatewayId.Value);
        Assert.NotEqual(partyId.Value, accountId.Value);
    }

    private sealed class TestDomainException(string code, string message) : DomainException(code, message);
}
