using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Ports;
using Chabokyaar.Application.Modules.AiFragrance.Services;
using Chabokyaar.Application.Modules.Commerce.Ports;

namespace Chabokyaar.Application.Modules.AiFragrance.Commands;

public sealed class SaveCustomerFormulaCommandHandler(
    ICustomerFormulaRepository formulaRepository,
    IAiFragranceInventoryPort inventoryPort,
    IAiFragranceFormulaSyncPort formulaSyncPort,
    TimeProvider timeProvider,
    ISalesCustomerRepository? customerRepository = null)
    : ICommandHandler<SaveCustomerFormulaCommand, AiFragranceResult<CustomerFormulaRowDto>>
{
    public async Task<AiFragranceResult<CustomerFormulaRowDto>> HandleAsync(
        SaveCustomerFormulaCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Title))
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.FormulaTitleRequired",
                "عنوان فرمول الزامی است.");

        string trimmedTitle = command.Title.Trim();
        if (trimmedTitle.Length > 120)
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.FormulaTitleTooLong",
                "عنوان فرمول نمی‌تواند بیش از ۱۲۰ نویسه باشد.");

        if (command.DefaultBottleGrams <= 0m || command.DefaultBottleGrams > 5_000m)
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.InvalidBottleGrams",
                "حجم شیشهٔ پیش‌فرض باید بزرگ‌تر از صفر باشد.");

        if (command.DefaultConcentrationPercent is <= 0m or > 100m)
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.InvalidConcentration",
                "درصد غلظت پیش‌فرض اسانس باید بین ۱ تا ۱۰۰ باشد.");

        var parts = command.Parts ?? [];
        if (parts.Count is < 2 or > 5)
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.InvalidPartsCount",
                "هر فرمول ترکیبی باید شامل ۲ تا ۵ اسانس باشد.");

        if (parts.Any(p => p.SharePercent <= 0 || p.SharePercent >= 100))
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.InvalidPartShare",
                "درصد سهم هر اسانس باید بزرگ‌تر از صفر باشد.");

        if (parts.Select(p => p.EssencePerfumeId).Distinct().Count() != parts.Count)
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.DuplicateEssenceInFormula",
                "یک اسانس نمی‌تواند بیش از یک بار در همان فرمول تکرار شود.");

        int totalShare = parts.Sum(p => p.SharePercent);
        if (totalShare != 100)
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.UnbalancedShares",
                $"جمع درصدهای اسانس باید دقیقاً ۱۰۰٪ باشد (مقدار فعلی: {totalShare}٪).");

        var essences = await inventoryPort.GetBulkEssencesAsync(cancellationToken);
        var essenceLookup = essences.ToDictionary(e => e.EssencePerfumeId);

        foreach (var part in parts)
        {
            if (!essenceLookup.ContainsKey(part.EssencePerfumeId))
            {
                return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                    "AiFragrance.EssenceNotFound",
                    $"اسانس انتخاب‌شده با شناسه {part.EssencePerfumeId} در موجودی کارگاه یافت نشد.");
            }
        }

        var currentState = await formulaRepository.ReadAsync(cancellationToken);
        CustomerFormulaEntry? existingEntry = null;
        if (command.FormulaId.HasValue)
        {
            if (command.FormulaId.Value == Guid.Empty)
                return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                    "AiFragrance.InvalidFormulaId",
                    "شناسهٔ فرمول معتبر نیست.");

            existingEntry = currentState.Formulas.FirstOrDefault(f => f.FormulaId == command.FormulaId.Value);
            if (existingEntry is null)
                return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                    "AiFragrance.FormulaNotFound",
                    "فرمول موردنظر برای ویرایش در دفترچه یافت نشد.");
        }

        string? resolvedCustomerName = string.IsNullOrWhiteSpace(command.CustomerName)
            ? null
            : command.CustomerName.Trim();

        string? resolvedCustomerPhone = string.IsNullOrWhiteSpace(command.CustomerPhone)
            ? null
            : command.CustomerPhone.Trim();

        if (command.CustomerPartyId.HasValue && resolvedCustomerName is null && customerRepository is not null)
        {
            var foundCustomer = await customerRepository.FindByIdAsync(command.CustomerPartyId.Value, cancellationToken);
            if (foundCustomer is not null && !foundCustomer.IsWalkIn)
            {
                resolvedCustomerName = foundCustomer.FullName;
                resolvedCustomerPhone ??= foundCustomer.PhoneNumber;
            }
        }

        var now = timeProvider.GetLocalNow();
        var candidateEntry = new CustomerFormulaEntry(
            FormulaId: existingEntry?.FormulaId ?? Guid.NewGuid(),
            Title: trimmedTitle,
            CustomerPartyId: command.CustomerPartyId,
            CustomerName: resolvedCustomerName,
            CustomerPhone: resolvedCustomerPhone,
            DefaultBottleGrams: command.DefaultBottleGrams,
            DefaultConcentrationPercent: command.DefaultConcentrationPercent,
            Parts: parts.Select(p => new CustomerFormulaPartEntry(p.EssencePerfumeId, p.SharePercent)).ToList(),
            RefillCount: existingEntry?.RefillCount ?? 0,
            LastRefilledOn: existingEntry?.LastRefilledOn,
            UpdatedAt: now,
            SellerNote: string.IsNullOrWhiteSpace(command.SellerNote) ? null : command.SellerNote.Trim());

        try
        {
            await formulaSyncPort.SyncFormulaAsync(candidateEntry, essences, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.CatalogSyncFailed",
                "همگام‌سازی فرمول با فهرست فروش با خطا مواجه شد؛ هیچ تغییری در دفترچه ثبت نشد.");
        }

        return await formulaRepository.WriteAsync(state =>
        {
            var updatedList = new List<CustomerFormulaEntry>(state.Formulas.Count + 1);
            bool replaced = false;

            foreach (var item in state.Formulas)
            {
                if (existingEntry is not null && item.FormulaId == existingEntry.FormulaId)
                {
                    updatedList.Add(candidateEntry);
                    replaced = true;
                }
                else
                {
                    updatedList.Add(item);
                }
            }

            if (existingEntry is not null && !replaced)
            {
                return (state, AiFragranceResult<CustomerFormulaRowDto>.Failure(
                    "AiFragrance.FormulaNotFound",
                    "فرمول موردنظر برای ویرایش در دفترچه یافت نشد."));
            }

            if (!replaced)
                updatedList.Add(candidateEntry);

            var nextState = new CustomerFormulaStoreState(
                Version: state.Version + 1,
                Formulas: updatedList);

            var dto = AiFragrancePresentationMapper.BuildCustomerFormulaRow(candidateEntry, essenceLookup);
            return (nextState, AiFragranceResult<CustomerFormulaRowDto>.Success(dto));
        }, cancellationToken);
    }
}

public sealed class RecordFormulaRefillCommandHandler(
    ICustomerFormulaRepository formulaRepository,
    IAiFragranceInventoryPort inventoryPort,
    IAiFragranceFormulaSyncPort formulaSyncPort,
    TimeProvider timeProvider)
    : ICommandHandler<RecordFormulaRefillCommand, AiFragranceResult<CustomerFormulaRowDto>>
{
    public async Task<AiFragranceResult<CustomerFormulaRowDto>> HandleAsync(
        RecordFormulaRefillCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.FormulaId == Guid.Empty)
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.InvalidFormulaId",
                "شناسهٔ فرمول مشتری نامعتبر است.");

        if (command.BottleGrams <= 0m || command.BottleGrams > 5_000m)
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.InvalidBottleGrams",
                "حجم شیشه برای شارژ مجدد باید بزرگ‌تر از صفر باشد.");

        if (command.ConcentrationPercent is <= 0m or > 100m)
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.InvalidConcentration",
                "درصد غلظت اسانس باید بین ۱ تا ۱۰۰ باشد.");

        var currentState = await formulaRepository.ReadAsync(cancellationToken);
        var existing = currentState.Formulas.FirstOrDefault(f => f.FormulaId == command.FormulaId);
        if (existing is null)
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.FormulaNotFound",
                "فرمول موردنظر در دفترچهٔ مشتریان یافت نشد.");

        var essences = await inventoryPort.GetBulkEssencesAsync(cancellationToken);
        var essenceLookup = essences.ToDictionary(e => e.EssencePerfumeId);

        decimal totalEssenceGrams = AiFragrancePresentationMapper.CalculateEssenceGrams(command.BottleGrams, command.ConcentrationPercent);
        var shares = existing.Parts.Select(p => p.SharePercent).ToList();
        var requiredGramsList = AiFragrancePresentationMapper.AllocateComponentGrams(
            totalEssenceGrams,
            shares,
            isBalanced100: shares.Sum() == 100);

        var shortages = new List<string>();
        for (int i = 0; i < existing.Parts.Count; i++)
        {
            var part = existing.Parts[i];
            decimal requiredGrams = requiredGramsList[i];
            essenceLookup.TryGetValue(part.EssencePerfumeId, out var essence);

            if (essence is null || !essence.IsActive || essence.AvailableGrams < requiredGrams)
            {
                string title = essence?.EssenceTitleFa ?? $"اسانس #{part.EssencePerfumeId}";
                shortages.Add(title);
            }
        }

        if (shortages.Count > 0)
        {
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.InsufficientEssenceStock",
                $"موجودی اسانس برای شارژ شیشهٔ {command.BottleGrams:0.##} گرمی کافی نیست: {string.Join("، ", shortages)}.");
        }

        var now = timeProvider.GetLocalNow();
        var updatedEntry = existing with
        {
            RefillCount = existing.RefillCount + 1,
            LastRefilledOn = DateOnly.FromDateTime(now.DateTime),
            UpdatedAt = now
        };

        try
        {
            await formulaSyncPort.SyncFormulaAsync(updatedEntry, essences, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            return AiFragranceResult<CustomerFormulaRowDto>.Failure(
                "AiFragrance.CatalogSyncFailed",
                "ثبت شارژ به دلیل خطای همگام‌سازی متوقف شد؛ سابقهٔ شارژ بدون تغییر باقی ماند.");
        }

        return await formulaRepository.WriteAsync(state =>
        {
            int idx = -1;
            var nextFormulas = new List<CustomerFormulaEntry>(state.Formulas.Count);
            for (int i = 0; i < state.Formulas.Count; i++)
            {
                if (state.Formulas[i].FormulaId == command.FormulaId)
                {
                    idx = i;
                    nextFormulas.Add(updatedEntry);
                }
                else
                {
                    nextFormulas.Add(state.Formulas[i]);
                }
            }

            if (idx < 0)
            {
                return (state, AiFragranceResult<CustomerFormulaRowDto>.Failure(
                    "AiFragrance.FormulaNotFound",
                    "فرمول موردنظر در دفترچهٔ مشتریان یافت نشد."));
            }

            var nextState = new CustomerFormulaStoreState(state.Version + 1, nextFormulas);
            var dto = AiFragrancePresentationMapper.BuildCustomerFormulaRow(updatedEntry, essenceLookup);
            return (nextState, AiFragranceResult<CustomerFormulaRowDto>.Success(dto));
        }, cancellationToken);
    }
}
