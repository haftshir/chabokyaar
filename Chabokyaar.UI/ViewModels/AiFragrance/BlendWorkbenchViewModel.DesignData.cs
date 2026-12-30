using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Core.AiFragrance.Domain;

namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class BlendWorkbenchViewModel
{
    partial void LoadDesignData()
    {
        ConcentrationChips.Add(new("20", "۲۰٪", 20m));
        ConcentrationChips.Add(new("40", "۴۰٪", 40m));
        ConcentrationChips.Add(new("60", "۶۰٪", 60m, true));
        ConcentrationChips.Add(new("80", "۸۰٪", 80m));
        ConcentrationChips.Add(new("100", "۱۰۰٪", 100m));

        Lines.Add(new WorkbenchLineItem(1, "اسانس عود سلطانی", "آتلیه", 50, 240m) { Grams = 9m });
        Lines.Add(new WorkbenchLineItem(2, "اسانس ترنج کالابریا", "آتلیه", 30, 180m) { Grams = 5.4m });
        Lines.Add(new WorkbenchLineItem(3, "اسانس مشک سفید", "آتلیه", 20, 150m) { Grams = 3.6m });

        Analysis = new ManualBlendAnalysisDto(
            IsBalanced: true,
            TotalPercent: 100,
            BalanceWarningFa: null,
            BottleGrams: 30m,
            ConcentrationPercent: 60m,
            TotalEssenceGrams: 18m,
            FixativeGrams: 12m,
            EstimatedPriceRials: 1_120_000m,
            HarmonyPercent: 89,
            Lines: [],
            Character: new SensoryCharacterDto(72, 38, 28, "ماندگاری بالا", "پخش بو متوسط رو به بالا", 8, 7, "گرم و چوبی"),
            Notes: new NotePyramidSummaryDto(["ترنج", "فلفل صورتی"], ["رز", "چوب سدر"], ["عود", "مشک سفید"], "چوبی ادویه‌ای"),
            BestOccasions: [new OccasionChipDto(Occasion.ExecutiveFormal, "رسمی و مدیریتی", 90, "مناسب جلسات")]);

        TopNotesText = "ترنج، فلفل صورتی";
        HeartNotesText = "رز، چوب سدر";
        BaseNotesText = "عود، مشک سفید";

        FooterMetrics.Add(new("جمع درصد", 100, "٪"));
        FooterMetrics.Add(new("وزن اسانس", 18m, "گرم", ValueFormat: "N2"));
        FooterMetrics.Add(new("فیکساتور", 12m, "گرم", ValueFormat: "N2"));
        FooterMetrics.Add(new("مبلغ تخمینی", 1_120_000m, "ریال"));
        Loaded = true;
    }
}
