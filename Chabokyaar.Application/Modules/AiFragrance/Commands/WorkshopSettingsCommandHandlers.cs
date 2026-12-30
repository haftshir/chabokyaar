using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Ports;
using Chabokyaar.Application.Modules.AiFragrance.Services;

namespace Chabokyaar.Application.Modules.AiFragrance.Commands;

public sealed class SaveWorkshopSettingsCommandHandler(
    IWorkshopSettingsRepository settingsRepository,
    IAiFragranceReferenceRepository referenceRepository)
    : ICommandHandler<SaveWorkshopSettingsCommand, AiFragranceResult<WorkshopSettingsDto>>
{
    public async Task<AiFragranceResult<WorkshopSettingsDto>> HandleAsync(
        SaveWorkshopSettingsCommand command,
        CancellationToken cancellationToken = default)
    {
        var input = command.Input;
        if (input is null)
            return AiFragranceResult<WorkshopSettingsDto>.Failure(
                "AiFragrance.NullSettingsInput",
                "اطلاعات تنظیمات کارگاه ارسال نشده است.");

        if (input.DefaultBottleGrams <= 0m || input.DefaultBottleGrams > 1_000m)
            return AiFragranceResult<WorkshopSettingsDto>.Failure(
                "AiFragrance.InvalidDefaultBottleGrams",
                "حجم شیشهٔ پیش‌فرض کارگاه باید بزرگ‌تر از صفر و حداکثر ۱۰۰۰ گرم باشد.");

        if (input.DefaultConcentrationPercent is <= 0m or > 100m)
            return AiFragranceResult<WorkshopSettingsDto>.Failure(
                "AiFragrance.InvalidDefaultConcentration",
                "درصد غلظت پیش‌فرض کارگاه باید بین ۱ تا ۱۰۰ باشد.");

        if (input.ShareStepPercent is not (5 or 10))
            return AiFragranceResult<WorkshopSettingsDto>.Failure(
                "AiFragrance.InvalidShareStepPercent",
                "دقت گام درصد در ترازوی کارگاه فقط ۵٪ یا ۱۰٪ مجاز است.");

        if (input.MaxEssencesInBlend is < 2 or > 5)
            return AiFragranceResult<WorkshopSettingsDto>.Failure(
                "AiFragrance.InvalidMaxEssencesInBlend",
                "حداکثر تعداد اسانس در هر ترکیب باید بین ۲ تا ۵ باشد.");

        if (!Enum.IsDefined(input.SearchSpeed) || !Enum.IsDefined(input.ProposalVariety))
            return AiFragranceResult<WorkshopSettingsDto>.Failure(
                "AiFragrance.InvalidWorkshopMode",
                "سبک سرعت یا تنوع پیشنهاددهی انتخاب‌شده معتبر نیست.");

        var references = await referenceRepository.GetAllAsync(cancellationToken);

        return await settingsRepository.WriteAsync(state =>
        {
            var nextState = new WorkshopSettingsState(
                Version: state.Version + 1,
                DefaultBottleGrams: input.DefaultBottleGrams,
                DefaultConcentrationPercent: input.DefaultConcentrationPercent,
                ShareStepPercent: input.ShareStepPercent,
                MaxEssencesInBlend: input.MaxEssencesInBlend,
                SearchSpeed: input.SearchSpeed,
                ProposalVariety: input.ProposalVariety);

            var dto = AiFragrancePresentationMapper.ToSettingsDto(nextState, references);
            return (nextState, AiFragranceResult<WorkshopSettingsDto>.Success(dto));
        }, cancellationToken);
    }
}

public sealed class ResetWorkshopSettingsCommandHandler(
    IWorkshopSettingsRepository settingsRepository,
    IAiFragranceReferenceRepository referenceRepository)
    : ICommandHandler<ResetWorkshopSettingsCommand, AiFragranceResult<WorkshopSettingsDto>>
{
    public async Task<AiFragranceResult<WorkshopSettingsDto>> HandleAsync(
        ResetWorkshopSettingsCommand command,
        CancellationToken cancellationToken = default)
    {
        var references = await referenceRepository.GetAllAsync(cancellationToken);

        return await settingsRepository.WriteAsync(state =>
        {
            var resetState = WorkshopSettingsState.CreateDefault(version: state.Version + 1);
            var dto = AiFragrancePresentationMapper.ToSettingsDto(resetState, references);
            return (resetState, AiFragranceResult<WorkshopSettingsDto>.Success(dto));
        }, cancellationToken);
    }
}
