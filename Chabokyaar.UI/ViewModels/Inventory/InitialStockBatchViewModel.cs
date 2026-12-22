using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using Chabokyaar.UI.Views.Inventory;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows;

namespace Chabokyaar.UI.ViewModels.Inventory;

public partial class InitialStockBatchViewModel : PageViewModelBase
{
    private readonly InitialStockSession? _session;
    private readonly IConfirmationService? _confirmation;
    private readonly bool _refresh;
    public bool HasCommitted { get; private set; }
    public event Action? CloseRequested;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(CountLabel))] private IReadOnlyList<InitialStockCardDto> cards = [];
    [ObservableProperty] private InitialStockCardDto? selectedCard;
    [ObservableProperty] private string message = "";
    public string CountLabel => PersianDigits.FormatNumber(Cards.Count) + " از ۲۰ محصول";
    public InitialStockBatchViewModel() { LoadDesignData(); }
    partial void LoadDesignData();
    public InitialStockBatchViewModel(InitialStockSession session, IConfirmationService confirmation, bool refresh)
    { _session = session; _confirmation = confirmation; _refresh = refresh; }
    private void Apply(InitialStockDraftDto? draft)
    { Cards = draft?.Cards.ToArray() ?? []; IsEmpty = Cards.Count == 0; }
    [RelayCommand]
    public Task ReloadAsync() => RunSafeAsync(async token =>
    {
        if (_session is null) return;
        Apply(await _session.Query<GetInitialStockDraftQuery, InitialStockDraftDto?>(new(_session.BatchId), token));
    }, "خواندن پیش‌نویس ناموفق بود.", "دوباره تلاش کنید.");
    [RelayCommand] private Task AddAsync() => EditCardAsync(null);
    [RelayCommand] private Task EditAsync() => SelectedCard is null ? Task.CompletedTask : EditCardAsync(SelectedCard);
    private async Task EditCardAsync(InitialStockCardDto? card)
    {
        if (_session is null || IsBusy || !Loaded || (card is null && Cards.Count >= 20)) return;
        using var vm = new InitialStockCardViewModel(_session, card);
        var window = new InitialStockCardWindow { DataContext = vm, Owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) };
        var accepted = window.ShowDialog() == true;
        if (vm.OpeningPosted) HasCommitted = true;
        if (accepted || vm.OpeningPosted) await ReloadAsync();
    }
    [RelayCommand]
    private async Task RemoveAsync()
    {
        if (_session is null || SelectedCard is not { } card || IsBusy || _confirmation is null) return;
        if (!await _confirmation.ConfirmMediumRiskAsync("حذف محصول", "این محصول از پیش‌نویس حذف شود؟")) return;
        await RunSafeAsync(async token => Apply(await _session.Command<RemoveInitialStockCardCommand, InitialStockDraftDto>(new(_session.BatchId, card.Id), token)),
            "حذف محصول انجام نشد.", "دوباره تلاش کنید.");
    }
    [RelayCommand]
    private async Task CommitAsync()
    {
        if (_session is null || IsBusy || Cards.Count == 0) return;
        await RunSafeAsync(async token =>
        {
            var result = await _session.Command<CommitInitialStockBatchCommand, InitialStockBatchResult>(new(_session.BatchId), token);
            if (result.Error is not null) { Error = new("ثبت بسته انجام نشد.", result.Error.Message, result.Error.ActionHint ?? "اصلاح و تلاش مجدد"); return; }
            HasCommitted = true;
            Message = PersianDigits.FormatNumber(result.Items.Length) + " قلم ثبت شد.";
            _session.StartNew(); Apply(null);
            if (_refresh || MessageBox.Show(Message + "\nآیا می‌خواهید گروه جدیدی اضافه کنید؟", "ثبت گروهی", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes)
                CloseRequested?.Invoke();
        }, "نتیجه ثبت مشخص نشد.", "با همین بسته دوباره تلاش کنید.");
    }
}
