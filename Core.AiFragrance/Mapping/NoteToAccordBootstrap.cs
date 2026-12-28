using Core.AiFragrance.Domain;

namespace Core.AiFragrance.Mapping;

/// <summary>
/// تبدیل‌کنندهٔ نت‌های فارسی (و اسلاگ‌های متناظر) به آکوردهای تخمینی
/// در مواردی که پروفایل عطر فاقد آکورد صریح است.
/// </summary>
public static class NoteToAccordBootstrap
{
    private static readonly (string Keyword, string AccordName, string AccordSlug)[] Rules =
    [
        // مرکباتی
        ("ترنج", "مرکباتی", "citrus"),
        ("برگاموت", "مرکباتی", "citrus"),
        ("لیمو", "مرکباتی", "citrus"),
        ("پرتقال", "مرکباتی", "citrus"),
        ("نارنگی", "مرکباتی", "citrus"),
        ("گریپ‌فروت", "مرکباتی", "citrus"),
        ("گریپ فروت", "مرکباتی", "citrus"),
        ("bergamot", "مرکباتی", "citrus"),
        ("lemon", "مرکباتی", "citrus"),

        // خنک و آبزی
        ("دریا", "دریایی", "marine"),
        ("آب", "آبزی", "aquatic"),
        ("نعناع", "تازه", "fresh"),
        ("mint", "تازه", "fresh"),

        // سبز و آروماتیک
        ("اسطوخودوس", "اسطوخودوس", "lavender"),
        ("لوندر", "اسطوخودوس", "lavender"),
        ("رزماری", "آروماتیک", "aromatic"),
        ("مریم‌گلی", "آروماتیک", "aromatic"),
        ("مریم گلی", "آروماتیک", "aromatic"),
        ("برگ بنفشه", "سبز", "green"),
        ("چای سبز", "سبز", "green"),

        // گلی
        ("رز", "رز", "rose"),
        ("یاس", "گل سفید", "white floral"),
        ("شکوفه پرتقال", "گل سفید", "white floral"),
        ("مریم", "گل سفید", "white floral"),
        ("نرگس", "گلی", "floral"),
        ("صدتومانی", "گلی", "floral"),

        // میوه‌ای
        ("آناناس", "میوه‌ای", "fruity"),
        ("سیب", "میوه‌ای", "fruity"),
        ("تمشک", "میوه‌ای", "fruity"),
        ("انگور فرنگی", "میوه‌ای", "fruity"),
        ("هلو", "میوه‌ای", "fruity"),
        ("گلابی", "میوه‌ای", "fruity"),

        // شیرین و گورماند
        ("وانیل", "وانیلی", "vanilla"),
        ("تونکا", "وانیلی", "vanilla"),
        ("کارامل", "کارامل", "caramel"),
        ("قهوه", "قهوه", "coffee"),
        ("کاکائو", "شکلات", "chocolate"),
        ("شکلات", "شکلات", "chocolate"),
        ("عسل", "شیرین", "sweet"),
        ("پرالین", "گورماند", "gourmand"),

        // کهربایی و شرقی
        ("کهربا", "کهربایی", "amber"),
        ("عنبر", "کهربایی", "amber"),
        ("آمبروکسان", "کهربایی", "amber"),
        ("لابدانوم", "صمغی", "resin"),
        ("بنزوئین", "بالزامیک", "balsamic"),
        ("کندر", "صمغی", "resin"),

        // چوبی و خاکی
        ("سدر", "چوبی", "woody"),
        ("صندل", "چوبی", "woody"),
        ("خس‌خس", "خاکی", "earthy"),
        ("وتیور", "خاکی", "earthy"),
        ("نعناع هندی", "خاکی", "earthy"),
        ("پچولی", "خاکی", "earthy"),
        ("خزه", "خزه‌ای", "mossy"),

        // چرمی
        ("چرم", "چرمی", "leather"),
        ("جیر", "جیر", "suede"),
        ("توس", "چرمی", "leather"),

        // ادویه‌ای
        ("فلفل صورتی", "ادویه‌ای خنک", "fresh spicy"),
        ("فلفل سیاه", "ادویه‌ای گرم", "warm spicy"),
        ("هل", "ادویه‌ای خنک", "fresh spicy"),
        ("دارچین", "ادویه‌ای گرم", "warm spicy"),
        ("جوز هندی", "ادویه‌ای گرم", "warm spicy"),
        ("زعفران", "ادویه‌ای گرم", "warm spicy"),
        ("زنجبیل", "ادویه‌ای خنک", "fresh spicy"),

        // عود، دودی و تنباکو
        ("عود", "عود", "oud"),
        ("دود", "دودی", "smoky"),
        ("بخور", "دودی", "smoky"),
        ("تنباکو", "تنباکو", "tobacco"),

        // مشکی و پودری
        ("مشک", "مشکی", "musky"),
        ("زنبق", "زنبق", "iris"),
        ("پودر", "پودری", "powdery")
    ];

    public static IReadOnlyList<PerfumeAccord> InferAccordsFromNotes(IReadOnlyList<PerfumeNote> notes)
    {
        if (notes.Count == 0) return [];

        var weights = new Dictionary<string, (string Name, double Weight)>(StringComparer.OrdinalIgnoreCase);

        foreach (var note in notes)
        {
            double tierWeight = note.Tier switch
            {
                NoteTier.Base => 1.0,
                NoteTier.Middle => 0.85,
                NoteTier.Top => 0.65,
                _ => 0.8
            };
            double noteWeight = (note.Weight > 0 ? note.Weight : 100.0) * tierWeight;

            foreach (var (keyword, accordName, accordSlug) in Rules)
            {
                if (note.NoteName.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    note.NoteSlug.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                {
                    if (weights.TryGetValue(accordSlug, out var existing))
                        weights[accordSlug] = (existing.Name, existing.Weight + noteWeight);
                    else
                        weights[accordSlug] = (accordName, noteWeight);
                }
            }
        }

        int id = 1;
        return weights
            .OrderByDescending(kv => kv.Value.Weight)
            .Select(kv => new PerfumeAccord(id++, kv.Value.Name, kv.Key, kv.Value.Weight))
            .ToList();
    }
}
