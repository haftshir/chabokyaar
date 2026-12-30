using Core.Treasury.Enums;
using Core.Treasury.Exceptions;

namespace Core.Treasury.ValueObjects;

public sealed record PaymentDetails
{
    public TreasuryPaymentMethod Method { get; }
    public Guid ResourceId { get; }
    public Guid? ChannelId { get; }
    public string? TrackingNumber { get; }

    private PaymentDetails(TreasuryPaymentMethod method, Guid resourceId, Guid? channelId, string? trackingNumber)
    {
        if (resourceId == Guid.Empty)
            throw new TreasuryDomainException("منبع پرداخت اجباری است.", "TREASURY_PAYMENT_RESOURCE_REQUIRED");
        if (channelId == Guid.Empty)
            throw new TreasuryDomainException("شناسه مسیر دریافت نامعتبر است.", "TREASURY_PAYMENT_CHANNEL_INVALID");

        Method = method;
        ResourceId = resourceId;
        ChannelId = channelId;
        TrackingNumber = string.IsNullOrWhiteSpace(trackingNumber) ? null : trackingNumber.Trim();
    }

    public static PaymentDetails Cash(Guid cashBoxId) => new(TreasuryPaymentMethod.Cash, cashBoxId, null, null);

    public static PaymentDetails CardToCard(Guid bankAccountId, string? trackingNumber = null) =>
        new(TreasuryPaymentMethod.CardToCard, bankAccountId, null, trackingNumber);

    public static PaymentDetails Pos(Guid bankAccountId, Guid terminalId, string? trackingNumber = null) =>
        new(TreasuryPaymentMethod.PosTerminal, bankAccountId, RequireChannel(terminalId), trackingNumber);

    public static PaymentDetails Gateway(Guid bankAccountId, Guid gatewayId, string? trackingNumber = null) =>
        new(TreasuryPaymentMethod.PaymentGateway, bankAccountId, RequireChannel(gatewayId), trackingNumber);

    private static Guid RequireChannel(Guid channelId)
    {
        if (channelId == Guid.Empty)
            throw new TreasuryDomainException("مسیر دریافت اجباری است.", "TREASURY_PAYMENT_CHANNEL_REQUIRED");
        return channelId;
    }
}
