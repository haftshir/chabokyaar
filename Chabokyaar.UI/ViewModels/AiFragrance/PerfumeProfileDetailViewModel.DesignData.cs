using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Core.AiFragrance.Domain;

namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class PerfumeProfileDetailViewModel
{
    partial void LoadDesignData()
    {
        Detail = new PerfumeProfileDetailDto(
            PerfumeId: 1,
            NameFa: "ساواج الکسیر",
            LatinName: "Sauvage Elixir",
            BrandName: "Dior",
            Gender: Gender.Male,
            GenderTitleFa: "مردانه",
            Year: 2021,
            ShortNarrativeFa: "رایحه‌ای غلیظ، ادویه‌ای و چوبی با ماندگاری بسیار بالا مناسب شب‌های خنک.",
            HasImage: true,
            ImageKey: null,
            IsEssenceInStock: true,
            DirectShopEssencePerfumeId: 1,
            AvailableEssenceGrams: 240m,
            StockStatusBadgeFa: "۲۴۰ گرم اسانس موجود",
            TemperamentTitleFa: "گرم و ادویه‌ای",
            BestSeasonTitleFa: "پاییز و زمستان",
            LongevityOutOfTen: 9,
            SillageOutOfTen: 8,
            Character: new SensoryCharacterDto(78, 30, 22, "ماندگاری بسیار بالا", "پخش بوی قوی", 9, 8, "گرم و ادویه‌ای"),
            Notes: new NotePyramidSummaryDto(["دارچین", "جوز هندی", "گریپ‌فروت"], ["اسطوخودوس"], ["چوب صندل", "کهربا", "پچولی"], "معطر ادویه‌ای"),
            TopOccasions:
            [
                new OccasionChipDto(Occasion.ExecutiveFormal, "رسمی و مدیریتی", 92, "بسیار هماهنگ با استایل رسمی"),
                new OccasionChipDto(Occasion.EveningOut, "مهمانی شبانه", 87, "حضور قوی در فضاهای شبانه")
            ],
            UnsuitableOccasionWarningFa: "نامناسب برای ورزش و ظهر گرم تابستان",
            PreviewBottleGrams: 30m,
            PreviewConcentrationPercent: 60m,
            SimilarReadyFormulas: []);

        TopNotesText = "دارچین، جوز هندی، گریپ‌فروت";
        HeartNotesText = "اسطوخودوس";
        BaseNotesText = "چوب صندل، کهربا، پچولی";
        Loaded = true;
    }
}
