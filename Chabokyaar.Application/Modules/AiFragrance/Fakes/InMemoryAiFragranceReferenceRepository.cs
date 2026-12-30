using Chabokyaar.Application.Modules.AiFragrance.Ports;
using Core.AiFragrance.Domain;

namespace Chabokyaar.Application.Modules.AiFragrance.Fakes;

public sealed class InMemoryAiFragranceReferenceRepository : IAiFragranceReferenceRepository
{
    private static readonly IReadOnlyList<ReferencePerfumeEntry> SeededPerfumes = BuildSeed();

    public Task<IReadOnlyList<ReferencePerfumeEntry>> GetAllAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(SeededPerfumes);
    }

    public Task<ReferencePerfumeEntry?> FindByIdAsync(int perfumeId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(SeededPerfumes.FirstOrDefault(p => p.Profile.Id == perfumeId));
    }

    private static IReadOnlyList<ReferencePerfumeEntry> BuildSeed() =>
    [
        new(
            Profile: new PerfumeProfile(
                id: 101,
                name: "کرید اونتوس",
                slug: "creed-aventus",
                brandId: 1,
                brandName: "Creed",
                year: 2010,
                gender: Gender.Male,
                concentration: "Eau de Parfum",
                ratingValue: 4.35,
                ratingCount: 18400,
                longevityScore: 0.78,
                sillageScore: 0.74,
                votes: new PerfumeVotes
                {
                    SeasonSpring = 85, SeasonSummer = 75, SeasonAutumn = 70, SeasonWinter = 40,
                    DaypartDay = 80, DaypartNight = 60,
                    GenderMale = 90, GenderMaleLean = 20, GenderUnisex = 10
                },
                notes:
                [
                    new(1, "آناناس", "pineapple", NoteTier.Top, 95),
                    new(2, "ترنج", "bergamot", NoteTier.Top, 85),
                    new(3, "سیب سبز", "apple", NoteTier.Top, 65),
                    new(4, "چوب توس", "birch", NoteTier.Middle, 90),
                    new(5, "نعناع هندی", "patchouli", NoteTier.Middle, 70),
                    new(6, "یاس", "jasmine", NoteTier.Middle, 50),
                    new(7, "مشک", "musk", NoteTier.Base, 85),
                    new(8, "خزه بلوط", "oakmoss", NoteTier.Base, 80),
                    new(9, "عنبر", "ambergris", NoteTier.Base, 75),
                    new(10, "وانیل", "vanilla", NoteTier.Base, 45)
                ],
                accords:
                [
                    new(1, "میوه‌ای", "fruity", 95),
                    new(2, "چوبی", "woody", 85),
                    new(3, "دودی", "smoky", 75),
                    new(4, "مرکباتی", "citrus", 70),
                    new(5, "مشکی", "musky", 60)
                ]),
            NameFa: "کرید اونتوس",
            LatinName: "Creed Aventus",
            BrandName: "Creed",
            HasImage: true,
            ImageKey: "Creed/101.jpg",
            ShortNarrativeFa: "شروعی شاداب از آناناس و ترنج روی بستری دودی، چوبی و باوقار؛ از محبوب‌ترین امضاهای مدیریتی چهارفصل."),

        new(
            Profile: new PerfumeProfile(
                id: 102,
                name: "دیور ساواج",
                slug: "dior-sauvage",
                brandId: 2,
                brandName: "Dior",
                year: 2015,
                gender: Gender.Male,
                concentration: "Eau de Toilette",
                ratingValue: 4.10,
                ratingCount: 24500,
                longevityScore: 0.80,
                sillageScore: 0.82,
                votes: new PerfumeVotes
                {
                    SeasonSpring = 80, SeasonSummer = 72, SeasonAutumn = 78, SeasonWinter = 65,
                    DaypartDay = 75, DaypartNight = 75,
                    GenderMale = 95, GenderMaleLean = 15
                },
                notes:
                [
                    new(2, "ترنج کالابریا", "bergamot", NoteTier.Top, 95),
                    new(11, "فلفل سیاه", "black-pepper", NoteTier.Top, 85),
                    new(12, "اسطوخودوس", "lavender", NoteTier.Middle, 80),
                    new(13, "فلفل صورتی", "pink-pepper", NoteTier.Middle, 70),
                    new(14, "خس‌خس", "vetiver", NoteTier.Middle, 60),
                    new(15, "آمبروکسان", "ambroxan", NoteTier.Base, 95),
                    new(16, "چوب سدر", "cedar", NoteTier.Base, 75)
                ],
                accords:
                [
                    new(6, "ادویه‌ای خنک", "fresh spicy", 95),
                    new(4, "مرکباتی", "citrus", 85),
                    new(7, "کهربایی", "amber", 80),
                    new(8, "آروماتیک", "aromatic", 75),
                    new(2, "چوبی", "woody", 55)
                ]),
            NameFa: "دیور ساواج",
            LatinName: "Dior Sauvage",
            BrandName: "Dior",
            HasImage: true,
            ImageKey: "Dior/102.jpg",
            ShortNarrativeFa: "انفجار ترنج تیز و فلفل با پس‌زمینهٔ تمیز و کهربایی آمبروکسان؛ پخش بوی مطمئن برای کار و شب‌گردی."),

        new(
            Profile: new PerfumeProfile(
                id: 103,
                name: "بلو د شنل",
                slug: "bleu-de-chanel",
                brandId: 3,
                brandName: "Chanel",
                year: 2010,
                gender: Gender.Male,
                concentration: "Eau de Parfum",
                ratingValue: 4.30,
                ratingCount: 19200,
                longevityScore: 0.75,
                sillageScore: 0.68,
                votes: new PerfumeVotes
                {
                    SeasonSpring = 85, SeasonSummer = 78, SeasonAutumn = 80, SeasonWinter = 60,
                    DaypartDay = 80, DaypartNight = 70,
                    GenderMale = 88, GenderMaleLean = 22
                },
                notes:
                [
                    new(17, "گریپ‌فروت", "grapefruit", NoteTier.Top, 92),
                    new(18, "لیمو", "lemon", NoteTier.Top, 80),
                    new(19, "نعناع", "mint", NoteTier.Top, 72),
                    new(20, "زنجبیل", "ginger", NoteTier.Middle, 78),
                    new(21, "جوز هندی", "nutmeg", NoteTier.Middle, 60),
                    new(6, "یاس", "jasmine", NoteTier.Middle, 50),
                    new(22, "کندر", "incense", NoteTier.Base, 82),
                    new(23, "چوب صندل", "sandalwood", NoteTier.Base, 80),
                    new(16, "چوب سدر", "cedar", NoteTier.Base, 78)
                ],
                accords:
                [
                    new(4, "مرکباتی", "citrus", 90),
                    new(2, "چوبی", "woody", 86),
                    new(8, "آروماتیک", "aromatic", 76),
                    new(6, "ادویه‌ای خنک", "fresh spicy", 72),
                    new(7, "کهربایی", "amber", 62)
                ]),
            NameFa: "بلو د شنل",
            LatinName: "Bleu de Chanel",
            BrandName: "Chanel",
            HasImage: true,
            ImageKey: "Chanel/103.jpg",
            ShortNarrativeFa: "تعادل شیک مرکبات خنک با چوب صندل و کندر ملایم؛ ایمن‌ترین انتخاب برای محیط اداری و جلسات رسمی."),

        new(
            Profile: new PerfumeProfile(
                id: 104,
                name: "تام فورد عود وود",
                slug: "tom-ford-oud-wood",
                brandId: 4,
                brandName: "Tom Ford",
                year: 2007,
                gender: Gender.Unisex,
                concentration: "Eau de Parfum",
                ratingValue: 4.38,
                ratingCount: 15800,
                longevityScore: 0.76,
                sillageScore: 0.65,
                votes: new PerfumeVotes
                {
                    SeasonWinter = 92, SeasonAutumn = 88, SeasonSpring = 35, SeasonSummer = 15,
                    DaypartDay = 40, DaypartNight = 85,
                    GenderMale = 65, GenderMaleLean = 30, GenderUnisex = 35, GenderFemaleLean = 10
                },
                notes:
                [
                    new(24, "هل", "cardamom", NoteTier.Top, 88),
                    new(13, "فلفل صورتی", "pink-pepper", NoteTier.Top, 70),
                    new(25, "عود", "oud", NoteTier.Middle, 96),
                    new(23, "چوب صندل", "sandalwood", NoteTier.Middle, 86),
                    new(14, "خس‌خس", "vetiver", NoteTier.Middle, 68),
                    new(26, "دانه تونکا", "tonka-bean", NoteTier.Base, 75),
                    new(27, "کهربا", "amber", NoteTier.Base, 80),
                    new(10, "وانیل", "vanilla", NoteTier.Base, 62)
                ],
                accords:
                [
                    new(9, "عود", "oud", 95),
                    new(2, "چوبی", "woody", 92),
                    new(10, "ادویه‌ای گرم", "warm spicy", 82),
                    new(7, "کهربایی", "amber", 74),
                    new(11, "وانیلی", "vanilla", 55)
                ]),
            NameFa: "تام فورد عود وود",
            LatinName: "Tom Ford Oud Wood",
            BrandName: "Tom Ford",
            HasImage: true,
            ImageKey: "TomFord/104.jpg",
            ShortNarrativeFa: "عود صیقل‌خورده، تمیز و اشرافی در کنار هل و چوب صندل کرمی؛ ایده‌آل برای شب‌های سرد و استایل رسمی."),

        new(
            Profile: new PerfumeProfile(
                id: 105,
                name: "باکارات رژ ۵۴۰",
                slug: "baccarat-rouge-540",
                brandId: 5,
                brandName: "Maison Francis Kurkdjian",
                year: 2015,
                gender: Gender.Unisex,
                concentration: "Eau de Parfum",
                ratingValue: 4.18,
                ratingCount: 22100,
                longevityScore: 0.90,
                sillageScore: 0.88,
                votes: new PerfumeVotes
                {
                    SeasonWinter = 88, SeasonAutumn = 85, SeasonSpring = 55, SeasonSummer = 30,
                    DaypartDay = 45, DaypartNight = 90,
                    GenderFemale = 45, GenderFemaleLean = 30, GenderUnisex = 55, GenderMaleLean = 20, GenderMale = 20
                },
                notes:
                [
                    new(28, "زعفران", "saffron", NoteTier.Top, 95),
                    new(6, "یاس", "jasmine", NoteTier.Top, 82),
                    new(29, "چوب عنبر", "amberwood", NoteTier.Middle, 94),
                    new(9, "عنبر", "ambergris", NoteTier.Middle, 88),
                    new(30, "صمغ صنوبر", "fir-resin", NoteTier.Base, 82),
                    new(16, "چوب سدر", "cedar", NoteTier.Base, 78)
                ],
                accords:
                [
                    new(7, "کهربایی", "amber", 96),
                    new(2, "چوبی", "woody", 82),
                    new(10, "ادویه‌ای گرم", "warm spicy", 80),
                    new(12, "شیرین", "sweet", 76),
                    new(13, "صمغی", "resin", 68)
                ]),
            NameFa: "باکارات رژ ۵۴۰",
            LatinName: "Baccarat Rouge 540",
            BrandName: "Maison Francis Kurkdjian",
            HasImage: true,
            ImageKey: "MFK/105.jpg",
            ShortNarrativeFa: "ترکیب درخشان زعفران، عنبر گرم و چوب سدر با خط بوی بلورین و ماندگاری خیره‌کننده برای مهمانی‌ها."),

        new(
            Profile: new PerfumeProfile(
                id: 106,
                name: "یارا لطافه",
                slug: "lattafa-yara",
                brandId: 6,
                brandName: "Lattafa",
                year: 2020,
                gender: Gender.Female,
                concentration: "Eau de Parfum",
                ratingValue: 4.15,
                ratingCount: 11400,
                longevityScore: 0.72,
                sillageScore: 0.66,
                votes: new PerfumeVotes
                {
                    SeasonSpring = 85, SeasonAutumn = 75, SeasonWinter = 70, SeasonSummer = 65,
                    DaypartDay = 80, DaypartNight = 65,
                    GenderFemale = 95, GenderFemaleLean = 15
                },
                notes:
                [
                    new(31, "نارنگی", "tangerine", NoteTier.Top, 80),
                    new(32, "ارکیده", "orchid", NoteTier.Top, 85),
                    new(33, "هلیوتروپ", "heliotrope", NoteTier.Top, 75),
                    new(34, "میوه‌های استوایی", "tropical-fruits", NoteTier.Middle, 88),
                    new(35, "آکورد گورماند", "gourmand-accord", NoteTier.Middle, 86),
                    new(10, "وانیل", "vanilla", NoteTier.Base, 95),
                    new(7, "مشک سفید", "white-musk", NoteTier.Base, 82),
                    new(23, "چوب صندل", "sandalwood", NoteTier.Base, 68)
                ],
                accords:
                [
                    new(12, "شیرین", "sweet", 95),
                    new(11, "وانیلی", "vanilla", 90),
                    new(14, "پودری", "powdery", 82),
                    new(1, "میوه‌ای", "fruity", 78),
                    new(15, "گلی", "floral", 65)
                ]),
            NameFa: "یارا لطافه",
            LatinName: "Lattafa Yara",
            BrandName: "Lattafa",
            HasImage: true,
            ImageKey: "Lattafa/106.jpg",
            ShortNarrativeFa: "ابر کرمی و لطیف از وانیل، میوه‌های شیرین و مشک پودری؛ پرفروش و دلنشین برای استفاده روزانه و دورهمی."),

        new(
            Profile: new PerfumeProfile(
                id: 107,
                name: "ایو سن لورن لیبر",
                slug: "ysl-libre",
                brandId: 7,
                brandName: "Yves Saint Laurent",
                year: 2019,
                gender: Gender.Female,
                concentration: "Eau de Parfum",
                ratingValue: 4.12,
                ratingCount: 16300,
                longevityScore: 0.80,
                sillageScore: 0.76,
                votes: new PerfumeVotes
                {
                    SeasonAutumn = 86, SeasonSpring = 82, SeasonWinter = 78, SeasonSummer = 50,
                    DaypartDay = 72, DaypartNight = 78,
                    GenderFemale = 88, GenderFemaleLean = 20, GenderUnisex = 12
                },
                notes:
                [
                    new(12, "اسطوخودوس", "lavender", NoteTier.Top, 92),
                    new(31, "ماندارین", "mandarin", NoteTier.Top, 80),
                    new(2, "ترنج", "bergamot", NoteTier.Top, 68),
                    new(36, "شکوفه پرتقال", "orange-blossom", NoteTier.Middle, 95),
                    new(6, "یاس", "jasmine", NoteTier.Middle, 82),
                    new(10, "وانیل ماداگاسکار", "vanilla", NoteTier.Base, 90),
                    new(7, "مشک", "musk", NoteTier.Base, 75),
                    new(27, "کهربا", "amber", NoteTier.Base, 72)
                ],
                accords:
                [
                    new(16, "گل سفید", "white floral", 94),
                    new(11, "وانیلی", "vanilla", 84),
                    new(17, "اسطوخودوس", "lavender", 82),
                    new(4, "مرکباتی", "citrus", 72),
                    new(12, "شیرین", "sweet", 66)
                ]),
            NameFa: "ایو سن لورن لیبر",
            LatinName: "YSL Libre",
            BrandName: "Yves Saint Laurent",
            HasImage: true,
            ImageKey: "YSL/107.jpg",
            ShortNarrativeFa: "تضاد مدرن شکوفه پرتقال و وانیل گرم با طراوت اسطوخودوس؛ زنانه، مقتدر و مناسب جلسات و مهمانی."),

        new(
            Profile: new PerfumeProfile(
                id: 108,
                name: "شنل کوکو مادمازل",
                slug: "chanel-coco-mademoiselle",
                brandId: 3,
                brandName: "Chanel",
                year: 2001,
                gender: Gender.Female,
                concentration: "Eau de Parfum",
                ratingValue: 4.25,
                ratingCount: 25100,
                longevityScore: 0.82,
                sillageScore: 0.78,
                votes: new PerfumeVotes
                {
                    SeasonSpring = 88, SeasonAutumn = 86, SeasonWinter = 72, SeasonSummer = 58,
                    DaypartDay = 78, DaypartNight = 74,
                    GenderFemale = 94, GenderFemaleLean = 12
                },
                notes:
                [
                    new(37, "پرتقال", "orange", NoteTier.Top, 92),
                    new(2, "ترنج", "bergamot", NoteTier.Top, 84),
                    new(17, "گریپ‌فروت", "grapefruit", NoteTier.Top, 65),
                    new(38, "رز", "rose", NoteTier.Middle, 92),
                    new(6, "یاس", "jasmine", NoteTier.Middle, 82),
                    new(5, "نعناع هندی", "patchouli", NoteTier.Base, 94),
                    new(10, "وانیل", "vanilla", NoteTier.Base, 72),
                    new(7, "مشک سفید", "white-musk", NoteTier.Base, 70)
                ],
                accords:
                [
                    new(4, "مرکباتی", "citrus", 90),
                    new(2, "چوبی", "woody", 82),
                    new(18, "رز", "rose", 80),
                    new(15, "گلی", "floral", 76),
                    new(12, "شیرین", "sweet", 68)
                ]),
            NameFa: "شنل کوکو مادمازل",
            LatinName: "Coco Mademoiselle",
            BrandName: "Chanel",
            HasImage: true,
            ImageKey: "Chanel/108.jpg",
            ShortNarrativeFa: "کلاسیک بی‌زمان از پرتقال تازه، رز لطیف و نعناع هندی شیک؛ مناسب چهارفصل و موقعیت‌های رسمی زنانه."),

        new(
            Profile: new PerfumeProfile(
                id: 109,
                name: "تام فورد توسکان لدر",
                slug: "tom-ford-tuscan-leather",
                brandId: 4,
                brandName: "Tom Ford",
                year: 2007,
                gender: Gender.Male,
                concentration: "Eau de Parfum",
                ratingValue: 4.32,
                ratingCount: 13900,
                longevityScore: 0.88,
                sillageScore: 0.82,
                votes: new PerfumeVotes
                {
                    SeasonWinter = 95, SeasonAutumn = 88, SeasonSpring = 25, SeasonSummer = 8,
                    DaypartDay = 30, DaypartNight = 92,
                    GenderMale = 78, GenderMaleLean = 25, GenderUnisex = 22
                },
                notes:
                [
                    new(28, "زعفران", "saffron", NoteTier.Top, 90),
                    new(39, "تمشک", "raspberry", NoteTier.Top, 88),
                    new(40, "آویشن", "thyme", NoteTier.Top, 65),
                    new(22, "کندر", "olibanum", NoteTier.Middle, 84),
                    new(6, "یاس شب‌بو", "jasmine", NoteTier.Middle, 60),
                    new(41, "چرم", "leather", NoteTier.Base, 98),
                    new(42, "جیر", "suede", NoteTier.Base, 88),
                    new(27, "کهربا", "amber", NoteTier.Base, 75)
                ],
                accords:
                [
                    new(19, "چرمی", "leather", 98),
                    new(1, "میوه‌ای", "fruity", 76),
                    new(3, "دودی", "smoky", 74),
                    new(7, "کهربایی", "amber", 70),
                    new(10, "ادویه‌ای گرم", "warm spicy", 68)
                ]),
            NameFa: "تام فورد توسکان لدر",
            LatinName: "Tom Ford Tuscan Leather",
            BrandName: "Tom Ford",
            HasImage: true,
            ImageKey: "TomFord/109.jpg",
            ShortNarrativeFa: "چرم اصیل و دودی که با زعفران و رگه‌ای از تمشک رام شده است؛ جسورانه، زمستانی و کاملاً رسمی."),

        new(
            Profile: new PerfumeProfile(
                id: 110,
                name: "آرمانی آکوا دی جیو",
                slug: "armani-acqua-di-gio",
                brandId: 8,
                brandName: "Giorgio Armani",
                year: 1996,
                gender: Gender.Male,
                concentration: "Eau de Toilette",
                ratingValue: 4.16,
                ratingCount: 21500,
                longevityScore: 0.64,
                sillageScore: 0.60,
                votes: new PerfumeVotes
                {
                    SeasonSummer = 96, SeasonSpring = 88, SeasonAutumn = 35, SeasonWinter = 15,
                    DaypartDay = 92, DaypartNight = 35,
                    GenderMale = 86, GenderMaleLean = 22, GenderUnisex = 15
                },
                notes:
                [
                    new(18, "لیمو", "lemon", NoteTier.Top, 92),
                    new(2, "ترنج", "bergamot", NoteTier.Top, 88),
                    new(37, "پرتقال", "orange", NoteTier.Top, 75),
                    new(43, "نت‌های دریایی", "sea-notes", NoteTier.Middle, 96),
                    new(44, "رزماری", "rosemary", NoteTier.Middle, 72),
                    new(7, "مشک سفید", "white-musk", NoteTier.Base, 82),
                    new(16, "چوب سدر", "cedar", NoteTier.Base, 74),
                    new(8, "خزه بلوط", "oakmoss", NoteTier.Base, 68)
                ],
                accords:
                [
                    new(20, "دریایی", "marine", 95),
                    new(4, "مرکباتی", "citrus", 92),
                    new(8, "آروماتیک", "aromatic", 80),
                    new(21, "خنک", "fresh", 88),
                    new(22, "سبز", "green", 64)
                ]),
            NameFa: "آرمانی آکوا دی جیو",
            LatinName: "Giorgio Armani Acqua di Giò",
            BrandName: "Giorgio Armani",
            HasImage: true,
            ImageKey: "Armani/110.jpg",
            ShortNarrativeFa: "نسیم دریا و مرکبات تازه؛ خنک‌ترین پایه برای روزهای گرم تابستان، ورزش و ترکیب‌های اسپرت."),

        new(
            Profile: new PerfumeProfile(
                id: 111,
                name: "مارلی پگاسوس",
                slug: "parfums-de-marly-pegasus",
                brandId: 9,
                brandName: "Parfums de Marly",
                year: 2011,
                gender: Gender.Male,
                concentration: "Eau de Parfum",
                ratingValue: 4.22,
                ratingCount: 9800,
                longevityScore: 0.84,
                sillageScore: 0.78,
                votes: new PerfumeVotes
                {
                    SeasonWinter = 88, SeasonAutumn = 84, SeasonSpring = 52, SeasonSummer = 22,
                    DaypartDay = 48, DaypartNight = 82,
                    GenderMale = 75, GenderMaleLean = 25, GenderUnisex = 20
                },
                notes:
                [
                    new(2, "ترنج", "bergamot", NoteTier.Top, 70),
                    new(33, "هلیوتروپ", "heliotrope", NoteTier.Top, 82),
                    new(45, "بادام تلخ", "bitter-almond", NoteTier.Middle, 95),
                    new(12, "اسطوخودوس", "lavender", NoteTier.Middle, 78),
                    new(10, "وانیل", "vanilla", NoteTier.Base, 92),
                    new(23, "چوب صندل", "sandalwood", NoteTier.Base, 82),
                    new(27, "کهربا", "amber", NoteTier.Base, 76)
                ],
                accords:
                [
                    new(11, "وانیلی", "vanilla", 92),
                    new(14, "پودری", "powdery", 88),
                    new(12, "شیرین", "sweet", 80),
                    new(2, "چوبی", "woody", 72),
                    new(17, "اسطوخودوس", "lavender", 68)
                ]),
            NameFa: "مارلی پگاسوس",
            LatinName: "Parfums de Marly Pegasus",
            BrandName: "Parfums de Marly",
            HasImage: false,
            ImageKey: null,
            ShortNarrativeFa: "ترکیب اشرافی بادام تلخ، وانیل پودری و اسطوخودوس؛ اسانس مستقیم در کارگاه موجود نیست اما مشابه ترکیبی آن قابل ساخت است."),

        new(
            Profile: new PerfumeProfile(
                id: 112,
                name: "ناسوماتو بلک افغانو",
                slug: "nasomatto-black-afgano",
                brandId: 10,
                brandName: "Nasomatto",
                year: 2009,
                gender: Gender.Unisex,
                concentration: "Extrait de Parfum",
                ratingValue: 4.14,
                ratingCount: 12100,
                longevityScore: 0.94,
                sillageScore: 0.89,
                votes: new PerfumeVotes
                {
                    SeasonWinter = 96, SeasonAutumn = 86, SeasonSpring = 20, SeasonSummer = 5,
                    DaypartDay = 20, DaypartNight = 95,
                    GenderMale = 72, GenderMaleLean = 28, GenderUnisex = 35
                },
                notes:
                [
                    new(46, "نت‌های سبز تیره", "green-notes", NoteTier.Top, 80),
                    new(47, "قهوه تلخ", "coffee", NoteTier.Middle, 88),
                    new(48, "تنباکو", "tobacco", NoteTier.Middle, 86),
                    new(30, "صمغ", "resins", NoteTier.Middle, 90),
                    new(25, "عود", "oud", NoteTier.Base, 96),
                    new(22, "بخور دودی", "incense", NoteTier.Base, 92)
                ],
                accords:
                [
                    new(9, "عود", "oud", 94),
                    new(3, "دودی", "smoky", 92),
                    new(13, "صمغی", "resin", 88),
                    new(2, "چوبی", "woody", 84),
                    new(23, "قهوه", "coffee", 76)
                ]),
            NameFa: "ناسوماتو بلک افغانو",
            LatinName: "Nasomatto Black Afgano",
            BrandName: "Nasomatto",
            HasImage: false,
            ImageKey: null,
            ShortNarrativeFa: "رایحهٔ تیره، دودی، صمغی و بسیار ماندگار؛ اسانس تک‌شیشه ناموجود است ولی با عود و چرم کارگاه جایگزین نزدیک دارد.")
    ];
}
