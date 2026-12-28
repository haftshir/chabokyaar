namespace Core.AiFragrance.Domain;

public enum Gender
{
    Unknown = 0,
    Male = 1,
    Female = 2,
    Unisex = 3
}

public enum NoteTier
{
    Unspecified = 0,
    Top = 1,
    Middle = 2,
    Base = 3
}

public enum Season
{
    Winter = 0,
    Spring = 1,
    Summer = 2,
    Autumn = 3
}

public enum Daypart
{
    Day = 0,
    Night = 1
}

public enum SimilarKind
{
    RemindsMeOf = 0,
    AlsoLiked = 1
}

public enum FragranceFamily
{
    Citrus = 0,
    FreshAquatic = 1,
    GreenAromatic = 2,
    Floral = 3,
    Fruity = 4,
    Woody = 5,
    Leather = 6,
    Spicy = 7,
    AmberOriental = 8,
    GourmandSweet = 9,
    OudSmoky = 10,
    MuskPowdery = 11
}

public enum Mood
{
    Warm = 0,
    Cool = 1,
    Fresh = 2,
    Sweet = 3,
    Dry = 4,
    Clean = 5,
    Dark = 6,
    Energetic = 7,
    Calm = 8
}

/// <summary>
/// مناسبت‌های کامل استفاده از عطر برای مشاوره در آتلیه رایحه.
/// </summary>
public enum Occasion
{
    DailyCasual = 0,         // روزمره و کژوال
    OfficeWork = 1,          // محیط کار و اداری
    SalesMeeting = 2,        // جلسه فروش، مذاکره و پرزنتیشن
    ExecutiveFormal = 3,     // رسمی، مدیریتی و تشریفاتی
    RomanticDate = 4,        // قرار عاشقانه
    EveningOut = 5,          // شب‌گردی و دورهمی دوستانه
    FamilyGathering = 6,     // جمع خانوادگی
    WeddingSpecial = 7,      // مراسم عروسی و مناسبت‌های خاص
    SportGym = 8,            // ورزش، باشگاه و فعالیت بدنی
    TravelSummer = 9,        // سفر، تفریح و هوای گرم
    WinterCozy = 10,         // محیط صمیمی و هوای سرد
    MeditationSignature = 11 // آرامش، استراحت و عطر امضا
}
