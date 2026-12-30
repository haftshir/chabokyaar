using Chabokyaar.Application.Modules.AiFragrance.Ports;

namespace Chabokyaar.Application.Modules.AiFragrance.Fakes;

public sealed class InMemoryCustomerFormulaRepository : ICustomerFormulaRepository
{
    private readonly object _gate = new();
    private CustomerFormulaStoreState _state = new(Version: 1, Formulas: BuildSeed());

    public Task<CustomerFormulaStoreState> ReadAsync(CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_state);
        }
    }

    public Task<TResult> WriteAsync<TResult>(
        Func<CustomerFormulaStoreState, (CustomerFormulaStoreState NextState, TResult Result)> transaction,
        CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var (nextState, result) = transaction(_state);
            cancellationToken.ThrowIfCancellationRequested();
            _state = nextState;
            return Task.FromResult(result);
        }
    }

    private static IReadOnlyList<CustomerFormulaEntry> BuildSeed() =>
    [
        new(
            FormulaId: Guid.Parse("81000000-0000-0000-0000-000000000001"),
            Title: "امضای شب مدیریتی",
            CustomerPartyId: Guid.Parse("10000000-0000-0000-0000-000000000002"),
            CustomerName: "امیر رضایی",
            CustomerPhone: "09123334455",
            DefaultBottleGrams: 30m,
            DefaultConcentrationPercent: 60m,
            Parts: [new(104, 60), new(102, 40)],
            RefillCount: 3,
            LastRefilledOn: new DateOnly(2026, 12, 18),
            UpdatedAt: new DateTimeOffset(2026, 12, 18, 17, 30, 0, TimeSpan.FromHours(3.5)),
            SellerNote: "ترجیح مشتری روی غلظت ۶۰٪ با اسپری فلزی مشکی است."),

        new(
            FormulaId: Guid.Parse("81000000-0000-0000-0000-000000000002"),
            Title: "نسیم خنک تابستانی",
            CustomerPartyId: Guid.Parse("10000000-0000-0000-0000-000000000001"),
            CustomerName: "مریم احمدی",
            CustomerPhone: "09121112233",
            DefaultBottleGrams: 50m,
            DefaultConcentrationPercent: 40m,
            Parts: [new(103, 50), new(110, 50)],
            RefillCount: 2,
            LastRefilledOn: new DateOnly(2026, 12, 10),
            UpdatedAt: new DateTimeOffset(2026, 12, 10, 12, 15, 0, TimeSpan.FromHours(3.5)),
            SellerNote: "برای مصرف روزانه محیط کار، پخش بوی ملایم."),

        new(
            FormulaId: Guid.Parse("81000000-0000-0000-0000-000000000003"),
            Title: "شیرین و مخملی مهمانی",
            CustomerPartyId: Guid.Parse("10000000-0000-0000-0000-000000000003"),
            CustomerName: "نازنین محمدی",
            CustomerPhone: "09357778899",
            DefaultBottleGrams: 30m,
            DefaultConcentrationPercent: 60m,
            Parts: [new(105, 55), new(106, 45)],
            RefillCount: 4,
            LastRefilledOn: new DateOnly(2026, 12, 22),
            UpdatedAt: new DateTimeOffset(2026, 12, 22, 19, 0, 0, TimeSpan.FromHours(3.5)),
            SellerNote: null),

        new(
            FormulaId: Guid.Parse("81000000-0000-0000-0000-000000000004"),
            Title: "ترکیب ویژه ویترین بهار",
            CustomerPartyId: null,
            CustomerName: null,
            CustomerPhone: null,
            DefaultBottleGrams: 30m,
            DefaultConcentrationPercent: 60m,
            Parts: [new(101, 50), new(103, 30), new(108, 20)],
            RefillCount: 5,
            LastRefilledOn: new DateOnly(2026, 12, 25),
            UpdatedAt: new DateTimeOffset(2026, 12, 25, 11, 0, 0, TimeSpan.FromHours(3.5)),
            SellerNote: "فرمول پیشنهادی عمومی ویترین برای مشتریان اسپرت‌پسند."),

        new(
            FormulaId: Guid.Parse("81000000-0000-0000-0000-000000000005"),
            Title: "ظرافت گلی روزانه",
            CustomerPartyId: Guid.Parse("10000000-0000-0000-0000-000000000005"),
            CustomerName: "سارا حسینی",
            CustomerPhone: "09102223344",
            DefaultBottleGrams: 20m,
            DefaultConcentrationPercent: 40m,
            Parts: [new(107, 65), new(108, 35)],
            RefillCount: 1,
            LastRefilledOn: new DateOnly(2026, 11, 29),
            UpdatedAt: new DateTimeOffset(2026, 11, 29, 16, 45, 0, TimeSpan.FromHours(3.5)),
            SellerNote: null),

        new(
            FormulaId: Guid.Parse("81000000-0000-0000-0000-000000000006"),
            Title: "چرم و عود تلخ زمستانی",
            CustomerPartyId: Guid.Parse("10000000-0000-0000-0000-000000000004"),
            CustomerName: "رضا کریمی",
            CustomerPhone: "09198887766",
            DefaultBottleGrams: 50m,
            DefaultConcentrationPercent: 60m,
            Parts: [new(109, 60), new(104, 40)],
            RefillCount: 2,
            LastRefilledOn: new DateOnly(2026, 11, 15),
            UpdatedAt: new DateTimeOffset(2026, 11, 15, 20, 10, 0, TimeSpan.FromHours(3.5)),
            SellerNote: "اسانس توسکان لدر رو به اتمام است؛ پیش از شارژ ۵۰ گرمی بررسی شود.")
    ];
}
