namespace Core.AiFragrance.Domain;

public sealed record BlendConstraint
{
    public Season? Season { get; init; }
    public Daypart? Daypart { get; init; }
    public Gender? Gender { get; init; }

    public IReadOnlyList<FragranceFamily> PreferredFamilies { get; init; } = [];
    public IReadOnlyList<Occasion> TargetOccasions { get; init; } = [];
    public IReadOnlyList<Mood> TargetMoods { get; init; } = [];

    // فیلترهای صریح آکورد و نوت (مثلاً: چرمی و خنک، یا بدون وانیل)
    public IReadOnlyList<string> PreferredAccordSlugs { get; init; } = [];
    public IReadOnlyList<string> ExcludedAccordSlugs { get; init; } = [];
    public IReadOnlyList<string> PreferredNoteSlugs { get; init; } = [];
    public IReadOnlyList<string> ExcludedNoteSlugs { get; init; } = [];

    public double? MinLongevity { get; init; }   // 0..1
    public double? MinSillage { get; init; }     // 0..1
    public double? MaxSillage { get; init; }     // 0..1

    public int MinComponents { get; init; } = 2;
    public int MaxComponents { get; init; } = 4;

    // وزن کل اسانس (گرم) و گام‌های عملی ترکیب (دقت decimal)
    public decimal TotalGrams { get; init; } = 20.0m;
    public int ShareStepPercent { get; init; } = 5;
    public int MinSharePercent { get; init; } = 15;
    public int MaxSharePercent { get; init; } = 70;

    // درصد غلظت اسانس خالص نسبت به کل (اختیاری؛ برای محاسبه مقدار فیکساتور)
    public decimal? EssenceConcentrationPercent { get; init; }

    public void Validate()
    {
        if (MinComponents < 1)
            throw new AiFragranceDomainException("AIF-MIN-COMPONENTS", "حداقل تعداد اسانس‌های ترکیب باید حداقل ۱ باشد.");
        if (MaxComponents < MinComponents)
            throw new AiFragranceDomainException("AIF-MAX-COMPONENTS", "حداکثر تعداد اسانس‌های ترکیب نمی‌تواند کمتر از حداقل باشد.");
        if (TotalGrams <= 0m)
            throw new AiFragranceDomainException("AIF-INVALID-GRAMS", "وزن کل اسانس باید بزرگ‌تر از صفر باشد.");
        if (ShareStepPercent is < 1 or > 50 || 100 % ShareStepPercent != 0)
            throw new AiFragranceDomainException("AIF-INVALID-STEP", "گام درصد ترکیب باید بین ۱ تا ۵۰ و مقسوم‌علیه ۱۰۰ باشد.");
        if (MinSharePercent is < 1 or > 100 || MaxSharePercent is < 1 or > 100 || MinSharePercent > MaxSharePercent)
            throw new AiFragranceDomainException("AIF-INVALID-SHARE-RANGE", "بازهٔ درصد سهم هر اسانس نامعتبر است.");
        if (MinLongevity is < 0 or > 1)
            throw new AiFragranceDomainException("AIF-INVALID-LONGEVITY", "حداقل ماندگاری باید بین ۰ و ۱ باشد.");
        if (MinSillage is < 0 or > 1)
            throw new AiFragranceDomainException("AIF-INVALID-MIN-SILLAGE", "حداقل پخش بو باید بین ۰ و ۱ باشد.");
        if (MaxSillage is < 0 or > 1)
            throw new AiFragranceDomainException("AIF-INVALID-MAX-SILLAGE", "حداکثر پخش بو باید بین ۰ و ۱ باشد.");
        if (MinSillage.HasValue && MaxSillage.HasValue && MinSillage > MaxSillage)
            throw new AiFragranceDomainException("AIF-SILLAGE-RANGE", "حداقل پخش بو نمی‌تواند از حداکثر بیشتر باشد.");
        if (EssenceConcentrationPercent is <= 0m or > 100m)
            throw new AiFragranceDomainException("AIF-INVALID-CONCENTRATION", "درصد غلظت اسانس باید بین ۰ (بزرگ‌تر از صفر) تا ۱۰۰ باشد.");
    }
}
