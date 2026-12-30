using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Core.AiFragrance.Domain;

namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class SmartProposalViewModel
{
    partial void LoadDesignData()
    {
        GenderChips.Add(new("Male", "مردانه", Gender.Male, true));
        GenderChips.Add(new("Female", "زنانه", Gender.Female));
        GenderChips.Add(new("Unisex", "اسپرت", Gender.Unisex));

        SeasonChips.Add(new("Spring", "بهار", Season.Spring));
        SeasonChips.Add(new("Summer", "تابستان", Season.Summer));
        SeasonChips.Add(new("Autumn", "پاییز", Season.Autumn, true));
        SeasonChips.Add(new("Winter", "زمستان", Season.Winter));

        DaypartChips.Add(new("Day", "روزانه", Daypart.Day));
        DaypartChips.Add(new("Night", "شب و مهمانی", Daypart.Night, true));

        BottlePresetChips.Add(new("20", "۲۰ گرم", 20m));
        BottlePresetChips.Add(new("30", "۳۰ گرم", 30m, true));
        BottlePresetChips.Add(new("50", "۵۰ گرم", 50m));
        BottlePresetChips.Add(new("100", "۱۰۰ گرم", 100m));

        ConcentrationChips.Add(new("20", "۲۰٪", 20m));
        ConcentrationChips.Add(new("40", "۴۰٪", 40m));
        ConcentrationChips.Add(new("60", "۶۰٪", 60m, true));
        ConcentrationChips.Add(new("80", "۸۰٪", 80m));
        ConcentrationChips.Add(new("100", "۱۰۰٪", 100m));

        ExcludedAccordTags.Add(new("vanilla", "وانیل"));

        HeroProposal = new BlendProposalCardDto(
            Rank: 1,
            IsHero: true,
            TitleFa: "عود سلطانی و ترنج",
            DistinctionBadgeFa: "بهترین هماهنگی با سلیقه مشتری",
            HarmonyPercent: 94,
            TemperamentSummaryFa: "گرم و چوبی با شروع مرکباتی",
            LongevityLabelFa: "ماندگاری بالا",
            SillageLabelFa: "پخش بوی متوسط رو به بالا",
            BottleGrams: 30m,
            ConcentrationPercent: 60m,
            TotalEssenceGrams: 18m,
            FixativeGrams: 12m,
            EstimatedPriceRials: 1_250_000m,
            Character: new SensoryCharacterDto(74, 38, 28, "ماندگاری بالا", "پخش بو متوسط", 8, 7, "گرم و چوبی"),
            Ingredients:
            [
                new BlendProposalIngredientDto(1, null, "اسانس عود سلطانی", "آتلیه", 60, 10.8m, 240m, 45_000m, 486_000m),
                new BlendProposalIngredientDto(2, null, "اسانس ترنج کالابریا", "آتلیه", 40, 7.2m, 180m, 35_000m, 252_000m)
            ]);

        HasProposals = true;
        Loaded = true;
    }
}
