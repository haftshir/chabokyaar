namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed record ProposalWizardIntent(int? BasePerfumeId, string? BasePerfumeTitle);

public sealed record WorkbenchSeedPart(int EssencePerfumeId, int SharePercent);

public sealed record WorkbenchBlendIntent(
    IReadOnlyList<WorkbenchSeedPart>? InitialParts,
    decimal? BottleGrams,
    decimal? ConcentrationPercent,
    Guid? EditingFormulaId = null);

public sealed record PerfumeDetailIntent(int PerfumeId);

public sealed record CustomerFormulasChanged;

public sealed record WorkshopSettingsChanged;
