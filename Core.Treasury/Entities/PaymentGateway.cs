using Core.SharedKernel;
using Core.SharedKernel.Ids;
using Core.Treasury.Exceptions;

namespace Core.Treasury.Entities;

public sealed class PaymentGateway : AggregateRoot<PaymentGatewayId>
{
    public string Title { get; private set; }
    public string GatewayCode { get; private set; }
    public BankAccountId BankAccountId { get; private set; }
    public bool IsActive { get; private set; }

    private PaymentGateway(PaymentGatewayId id, string title, string gatewayCode, BankAccountId bankAccountId) : base(id)
    {
        Title = title; GatewayCode = gatewayCode; BankAccountId = bankAccountId; IsActive = true;
    }

    public static PaymentGateway Create(string title, string gatewayCode, BankAccountId bankAccountId)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new TreasuryDomainException("عنوان درگاه اجباری است.", "TREASURY_GATEWAY_TITLE_REQUIRED");
        if (string.IsNullOrWhiteSpace(gatewayCode)) throw new TreasuryDomainException("شناسه درگاه اجباری است.", "TREASURY_GATEWAY_CODE_REQUIRED");
        if (bankAccountId.Value == Guid.Empty) throw new TreasuryDomainException("اتصال درگاه به حساب بانکی اجباری است.", "TREASURY_GATEWAY_BANK_REQUIRED");
        return new PaymentGateway(PaymentGatewayId.New(), title.Trim(), gatewayCode.Trim(), bankAccountId);
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
    public void ChangeBankAccount(BankAccountId bankAccountId)
    {
        if (bankAccountId.Value == Guid.Empty) throw new TreasuryDomainException("اتصال درگاه به حساب بانکی اجباری است.", "TREASURY_GATEWAY_BANK_REQUIRED");
        BankAccountId = bankAccountId;
    }
}
