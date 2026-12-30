using Chabokyaar.Application.Abstractions;
using Chabokyaar.Application.Modules.AiFragrance.Commands;
using Chabokyaar.Application.Modules.AiFragrance.DTOs;
using Chabokyaar.Application.Modules.AiFragrance.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels.AiFragrance;

public sealed partial class PerfumeProfileDetailViewModel : PageViewModelBase, INavigationAware<PerfumeDetailIntent>
{
    private readonly IQueryHandler<GetPerfumeProfileDetailQuery, AiFragranceResult<PerfumeProfileDetailDto>>? _query;
    private readonly ICommandHandler<SaveCustomerFormulaCommand, AiFragranceResult<CustomerFormulaRowDto>>? _saveCommand;
    private readonly INavigationService? _navigation;
    private readonly IInteractionService? _interactions;
    private readonly IToastService? _toast;
    private readonly IModuleEventBus? _events;

    private int _perfumeId = 1;

    [ObservableProperty] private PerfumeProfileDetailDto? detail;
    [ObservableProperty] private string topNotesText = "—";
    [ObservableProperty] private string heartNotesText = "—";
    [ObservableProperty] private string baseNotesText = "—";

    public PerfumeProfileDetailViewModel()
    {
        if (DesignMode.IsInDesign)
            LoadDesignData();
    }

    public PerfumeProfileDetailViewModel(
        IQueryHandler<GetPerfumeProfileDetailQuery, AiFragranceResult<PerfumeProfileDetailDto>> query,
        ICommandHandler<SaveCustomerFormulaCommand, AiFragranceResult<CustomerFormulaRowDto>> saveCommand,
        INavigationService navigation,
        IInteractionService interactions,
        IToastService toast,
        IModuleEventBus events)
    {
        _query = query;
        _saveCommand = saveCommand;
        _navigation = navigation;
        _interactions = interactions;
        _toast = toast;
        _events = events;
    }

    public Task ApplyNavigationIntentAsync(PerfumeDetailIntent intent)
    {
        _perfumeId = intent.PerfumeId;
        return Task.CompletedTask;
    }

    public Task OnNavigatedToAsync() => LoadAsync();

    public Task OnNavigatedFromAsync() => Task.CompletedTask;

    private async Task LoadAsync()
    {
        await RunSafeAsync(async ct =>
        {
            if (_query is null)
            {
                LoadDesignData();
                return;
            }

            var wrapped = await _query.HandleAsync(new GetPerfumeProfileDetailQuery(_perfumeId), ct);
            if (!wrapped.IsSuccess || wrapped.Value is null)
            {
                Error = new PageError(
                    "بارگذاری شناسنامه عطر انجام نشد.",
                    wrapped.Error?.Message ?? "عطر یافت نشد.",
                    wrapped.Error?.ActionHint ?? "به ویترین عطرها برگردید.");
                return;
            }
            var dto = wrapped.Value;
            Detail = dto;
            TopNotesText = dto.Notes.TopNotesFa.Count > 0 ? string.Join("، ", dto.Notes.TopNotesFa) : "—";
            HeartNotesText = dto.Notes.HeartNotesFa.Count > 0 ? string.Join("، ", dto.Notes.HeartNotesFa) : "—";
            BaseNotesText = dto.Notes.BaseNotesFa.Count > 0 ? string.Join("، ", dto.Notes.BaseNotesFa) : "—";
            IsEmpty = false;
        },
        errorWhat: "بارگذاری شناسنامه عطر انجام نشد.",
        errorActionHint: "دوباره تلاش کنید یا به ویترین برگردید.");
    }

    [RelayCommand]
    private Task BackAsync() => _navigation is null ? Task.CompletedTask : _navigation.GoBackAsync();

    [RelayCommand]
    private Task OpenWizardFromPerfumeAsync()
    {
        if (Detail is null || _navigation is null)
            return Task.CompletedTask;

        return _navigation.NavigateToAsync("ai-fragrance/wizard", new ProposalWizardIntent(Detail.PerfumeId, Detail.NameFa));
    }

    [RelayCommand]
    private Task SendSimilarToWorkbenchAsync(BlendProposalCardDto? proposal)
    {
        if (proposal is null || _navigation is null)
            return Task.CompletedTask;

        var parts = proposal.Ingredients.Select(i => new WorkbenchSeedPart(i.EssencePerfumeId, i.SharePercent)).ToList();
        return _navigation.NavigateToAsync("ai-fragrance/workbench", new WorkbenchBlendIntent(parts, proposal.BottleGrams, proposal.ConcentrationPercent));
    }

    [RelayCommand]
    private Task SavePrimarySimilarAsync()
    {
        var first = Detail?.SimilarReadyFormulas.FirstOrDefault();
        return first is null ? Task.CompletedTask : SaveSimilarFormulaAsync(first);
    }

    [RelayCommand]
    private async Task SaveSimilarFormulaAsync(BlendProposalCardDto? proposal)
    {
        if (proposal is null || _interactions is null || _saveCommand is null)
            return;

        var parts = proposal.Ingredients.Select(i => new FormulaPartInputDto(i.EssencePerfumeId, i.SharePercent)).ToList();
        var result = await _interactions.ShowModalAsync<SaveFormulaModalViewModel, CustomerFormulaRowDto>(
            "ثبت فرمول مشابه",
            done => new SaveFormulaModalViewModel(
                initialTitle: $"{Detail?.NameFa ?? proposal.TitleFa} (مشابه)",
                bottleGrams: proposal.BottleGrams,
                concentrationPercent: proposal.ConcentrationPercent,
                totalEssenceGrams: proposal.TotalEssenceGrams,
                fixativeGrams: proposal.FixativeGrams,
                parts: parts,
                saveCommand: _saveCommand,
                complete: done),
            InteractionContentLayout.FormShell);

        if (result.IsAccepted && result.Value is not null)
        {
            _events?.Publish(new CustomerFormulasChanged());
            _toast?.ShowSuccess($"فرمول «{result.Value.Title}» ثبت شد.");
        }
    }

    partial void LoadDesignData();
}
