using Chabokyaar.Application.Modules.AiFragrance.DTOs;

namespace Chabokyaar.Application.Modules.AiFragrance.Commands;

public sealed record SaveCustomerFormulaCommand(
    Guid? FormulaId,
    string Title,
    Guid? CustomerPartyId,
    string? CustomerName,
    string? CustomerPhone,
    decimal DefaultBottleGrams,
    decimal DefaultConcentrationPercent,
    IReadOnlyList<FormulaPartInputDto> Parts,
    string? SellerNote = null);

public sealed record RecordFormulaRefillCommand(
    Guid FormulaId,
    decimal BottleGrams,
    decimal ConcentrationPercent);

public sealed record SaveWorkshopSettingsCommand(
    WorkshopSettingsInputDto Input);

public sealed record ResetWorkshopSettingsCommand();
