using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Queries;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.Immutable;
using System.Globalization;

namespace Chabokyaar.UI.ViewModels.Inventory;

public partial class StocktakingViewModel : PageViewModelBase, IDirtyState
{
    private readonly InitialStockSession? _session;
    private readonly IConfirmationService? _confirmation;
    private readonly Dictionary<Guid, string> _names = [];
    private readonly SemaphoreSlim _operationGate = new(1, 1);
    private int _page = 1, _total;
    private const int PageSize = 25;
    [ObservableProperty] private IReadOnlyList<WarehouseDto> warehouses = [];
    [ObservableProperty] private WarehouseDto? warehouse;
    [ObservableProperty] private IReadOnlyList<CountDocumentRow> documents = [];
    [ObservableProperty] private IReadOnlyList<CountEditorRow> rows = [];
    [ObservableProperty] private IReadOnlyList<PostedCountRow> postedRows = [];
    [ObservableProperty] private CountDocumentDto? document;
    [ObservableProperty] private bool reviewing;
    [ObservableProperty] private string search = "";
    [ObservableProperty] private string pageLabel = "";
    [ObservableProperty] private string pageInput = "۱";
    [ObservableProperty] private string summary = "";
    [ObservableProperty] private IReadOnlyList<CatalogItemDto> catalog = [];
    [ObservableProperty] private CatalogItemDto? selectedItem;
    [ObservableProperty] private string itemSearch = "";
    [ObservableProperty] private string itemQuantity = "";
    [ObservableProperty] private bool addingItem;
    private int _catalogPage = 1, _catalogTotal;
    public bool Listing => Document is null;
    public bool Editing => Document is { PostedAt: null };
    public bool Counting => Editing && !Reviewing;
    public bool ReviewingCount => Editing && Reviewing;
    public bool ShowPaging => !Posted;
    public bool Posted => Document?.PostedAt is not null;
    public string Title => Listing ? "انبارگردانی" : Posted ? "سند قطعی انبارگردانی" : Reviewing ? "بازبینی مغایرت‌ها" : "شمارش فیزیکی";
    public string WarehouseName => Documents.FirstOrDefault(row => row.Source.Id == Document?.Id)?.WarehouseName ?? Warehouses.FirstOrDefault(item => item.Id == Document?.WarehouseId)?.Name ?? "";
    public bool HasUnsavedChanges => Rows.Any(row => row.Dirty) || AddingItem;
    public string UnsavedChangesDescription => "شمارش واردشده هنوز ذخیره نشده است.";
    public StocktakingViewModel() { LoadDesignData(); }
    partial void LoadDesignData();
    public StocktakingViewModel(InitialStockSession session, IConfirmationService confirmation) { _session = session; _confirmation = confirmation; }
    partial void OnDocumentChanged(CountDocumentDto? value) { OnPropertyChanged(nameof(Listing)); OnPropertyChanged(nameof(Editing)); OnPropertyChanged(nameof(Posted)); OnPropertyChanged(nameof(Title)); OnPropertyChanged(nameof(WarehouseName)); OnPropertyChanged(nameof(Counting)); OnPropertyChanged(nameof(ReviewingCount)); OnPropertyChanged(nameof(ShowPaging)); }
    partial void OnReviewingChanged(bool value) { OnPropertyChanged(nameof(Title)); OnPropertyChanged(nameof(Counting)); OnPropertyChanged(nameof(ReviewingCount)); }
    private static T Require<T>(InventoryResult<T> result) => result.Error is {} error ? throw new InvalidOperationException(error.Message) : result.Value!;
    private async Task Execute(Func<CancellationToken, Task> action)
    {
        await _operationGate.WaitAsync();
        try
        {
            await RunSafeAsync(async token =>
            {
                try { await action(token); } catch (InvalidOperationException ex) { Error = new("عملیات شمارش انجام نشد", ex.Message, "اطلاعات را اصلاح و دوباره تلاش کنید."); }
            }, "عملیات شمارش ناموفق بود", "دوباره تلاش کنید.");
        }
        finally { _operationGate.Release(); }
    }
    private async Task ReadAsync(CancellationToken token)
    {
        if (_session is null) return;
        if (Document is null)
        {
            var all = Require(await _session.Query<GetWarehousesQuery, InventoryResult<IReadOnlyList<WarehouseDto>>>(new(), token));
            Warehouses = all.Where(item => item.IsActive).ToArray(); Warehouse = Warehouses.FirstOrDefault(item => item.Id == Warehouse?.Id) ?? Warehouses.FirstOrDefault();
            var data = Require(await _session.Query<GetCountDocumentsQuery, InventoryResult<PagedResult<CountDocumentDto>>>(new(PageNumber: _page, PageSize: PageSize), token));
            Documents = data.Items.Select(item => new CountDocumentRow(item, all.FirstOrDefault(wh => wh.Id == item.WarehouseId)?.Name ?? "")).ToArray();
            _total = data.TotalCount; IsEmpty = Documents.Count == 0;
        }
        else if (Posted)
        {
            for (var number = 1; ; number++)
            {
                var data = await _session.Query<GetStoreCatalogItemsQuery, PagedResult<CatalogItemDto>>(new(PageNumber: number, PageSize: 200), token);
                foreach (var item in data.Items) _names[item.Id] = item.Name;
                if (number * 200 >= data.TotalCount || data.Items.Count == 0) break;
            }
            PostedRows = Document.Lines.Select(line => new PostedCountRow(_names.GetValueOrDefault(line.Input.ProductId, line.Input.ProductId.ToString()), line)).ToArray();
            IsEmpty = PostedRows.Count == 0;
        }
        else
        {
            var data = Require(await _session.Query<ReviewCountQuery, InventoryResult<PagedResult<CountReviewRowDto>>>(new(Document.Id, _page, PageSize, Search), token));
            var stats = Require(await _session.Query<GetCountSummaryQuery, InventoryResult<CountSummaryDto>>(new(Document.Id), token));
            Rows = data.Items.Select(item => new CountEditorRow(item, Document.Lines.FirstOrDefault(line => line.Input.ProductId == item.ProductId))).ToArray();
            SetSummary(stats);
            _total = data.TotalCount; IsEmpty = Rows.Count == 0;
        }
        PageInput = Number(_page);
        PageLabel = $"از {Number(Math.Max(1, (_total + PageSize - 1) / PageSize))}";
    }
    private void SetSummary(CountSummaryDto stats) => Summary = $"اقلام: {Number(stats.Total)}   شمارش‌شده: {Number(stats.Counted)}   شمارش‌نشده: {Number(stats.Uncounted)}   کسری: {Number(stats.Shortage)}   اضافه: {Number(stats.Surplus)}   برابر: {Number(stats.Equal)}";
    public async Task ReviewQuantityAsync(CountEditorRow row)
    {
        if (_session is null || !Editing || !Rows.Contains(row) || !row.QuantityChanged) return;
        await Execute(async token =>
        {
            if (!Editing || !Rows.Contains(row) || !row.QuantityChanged) return;
            Document = Require(await _session.Command<SaveCountLineCommand, InventoryResult<CountDocumentDto>>(new(Document!.Id, row.Input(), true), token));
            row.MarkSaved();
            var data = Require(await _session.Query<ReviewCountQuery, InventoryResult<PagedResult<CountReviewRowDto>>>(new(Document.Id, _page, PageSize, Search), token));
            foreach (var current in Rows)
                if (data.Items.FirstOrDefault(item => item.ProductId == current.Source.ProductId) is {} updated) current.ApplyReview(updated);
            SetSummary(Require(await _session.Query<GetCountSummaryQuery, InventoryResult<CountSummaryDto>>(new(Document.Id), token)));
        });
    }
    internal static string Number(decimal? value) => value is null ? "—" : PersianDigits.ToFa(value.Value.ToString("#,##0.###", CultureInfo.InvariantCulture));
    internal static decimal Parse(string value) => decimal.TryParse(PersianDigits.ToEn(value.Replace("٬", "").Replace(",", "").Trim()), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ? number : throw new InvalidOperationException("مقدار عددی معتبر وارد کنید.");
    private async Task SaveRowsAsync(CancellationToken token)
    {
        if (_session is null || !Editing) return;
        foreach (var row in Rows.Where(item => item.Dirty))
        {
            var input = row.Input();
            Document = Require(await _session.Command<SaveCountLineCommand, InventoryResult<CountDocumentDto>>(new(Document!.Id, input, row.QuantityChanged), token));
            row.MarkSaved();
        }
    }
    [RelayCommand] public Task ReloadAsync() => Execute(async token => { await SaveRowsAsync(token); await ReadAsync(token); });
    [RelayCommand] private Task StartAsync() => Execute(async token =>
    {
        if (_session is null || Warehouse is null) return;
        Document = Require(await _session.Command<StartCountCommand, InventoryResult<CountDocumentDto>>(new(Guid.NewGuid(), Warehouse.Id), token)); _page = 1; Search = ""; Reviewing = false; await ReadAsync(token);
    });
    [RelayCommand] private Task OpenAsync(CountDocumentRow row) => Execute(async token => { Document = row.Source; Search = ""; _page = 1; Reviewing = false; await ReadAsync(token); });
    [RelayCommand] private Task BackAsync() => Execute(async token => { await SaveRowsAsync(token); Document = null; Rows = []; AddingItem = false; _page = 1; Search = ""; Reviewing = false; await ReadAsync(token); });
    [RelayCommand] private Task NextAsync() => Execute(async token => { await SaveRowsAsync(token); if (_page * PageSize < _total) _page++; await ReadAsync(token); });
    [RelayCommand] private Task PreviousAsync() => Execute(async token => { await SaveRowsAsync(token); if (_page > 1) _page--; await ReadAsync(token); });
    [RelayCommand] private Task GoToPageAsync() => Execute(async token =>
    {
        await SaveRowsAsync(token);
        if (!int.TryParse(PersianDigits.ToEn(PageInput.Trim()), out var target)) throw new InvalidOperationException("شماره صفحه معتبر نیست.");
        _page = Math.Clamp(target, 1, Math.Max(1, (_total + PageSize - 1) / PageSize)); await ReadAsync(token);
    });
    [RelayCommand] private Task SearchAsync() => Execute(async token => { await SaveRowsAsync(token); _page = 1; await ReadAsync(token); });
    [RelayCommand] private Task ReviewAsync() => Execute(async token => { await SaveRowsAsync(token); await ReadAsync(token); });
    [RelayCommand] private async Task FillAsync()
    {
        if (_session is null || !Editing || _confirmation is null || !await _confirmation.ConfirmMediumRiskAsync("پر کردن دفتری", "ردیف‌های شمارش‌نشده همین صفحه با مانده دفتری پر شوند؟")) return;
        await Execute(async token => { await SaveRowsAsync(token); Document = Require(await _session.Command<FillUncountedPageCommand, InventoryResult<CountDocumentDto>>(new(Document!.Id, Rows.Select(row => row.Source.ProductId).ToImmutableArray()), token)); await ReadAsync(token); });
    }
    [RelayCommand] private async Task PostAsync()
    {
        if (_session is null || _confirmation is null || !Editing) return;
        await Execute(async token =>
        {
            await SaveRowsAsync(token);
            var stats = Require(await _session.Query<GetCountSummaryQuery, InventoryResult<CountSummaryDto>>(new(Document!.Id), token));
            if (!await _confirmation.ConfirmMediumRiskAsync("ثبت قطعی انبارگردانی", $"{Number(stats.Shortage + stats.Surplus)} ردیف اختلاف و {Number(stats.Equal)} ردیف برابر؛ ثبت اتمیک سند انجام شود؟")) return;
            Document = Require(await _session.Command<PostCountCommand, InventoryResult<CountDocumentDto>>(new(Document.Id), token)); Rows = []; await ReadAsync(token);
        });
    }
    private async Task ReadCatalogAsync(CancellationToken token)
    {
        if (_session is null) return;
        var data = await _session.Query<GetStoreCatalogItemsQuery, PagedResult<CatalogItemDto>>(new(ItemSearch, PageNumber: _catalogPage, PageSize: PageSize), token);
        Catalog = data.Items; _catalogTotal = data.TotalCount;
    }
    [RelayCommand] private Task AddItemAsync() => Execute(async token => { AddingItem = true; ItemSearch = ""; ItemQuantity = ""; _catalogPage = 1; await ReadCatalogAsync(token); });
    [RelayCommand] private Task FindItemAsync() => Execute(async token => { _catalogPage = 1; await ReadCatalogAsync(token); });
    [RelayCommand] private Task NextCatalogAsync() => Execute(async token => { if (_catalogPage * PageSize < _catalogTotal) _catalogPage++; await ReadCatalogAsync(token); });
    [RelayCommand] private Task PreviousCatalogAsync() => Execute(async token => { if (_catalogPage > 1) _catalogPage--; await ReadCatalogAsync(token); });
    [RelayCommand] private void CancelItem() => AddingItem = false;
    [RelayCommand] private Task SaveItemAsync() => Execute(async token =>
    {
        if (_session is null || SelectedItem is null || !Editing) return;
        await SaveRowsAsync(token);
        if (Document!.Lines.Any(line => line.Input.ProductId == SelectedItem.Id)) throw new InvalidOperationException("این قلم قبلاً شمارش شده است؛ از جدول شمارش ویرایش کنید.");
        Document = Require(await _session.Command<SaveCountLineCommand, InventoryResult<CountDocumentDto>>(new(Document.Id, new(SelectedItem.Id, Parse(ItemQuantity))), token)); AddingItem = false; Search = SelectedItem.Name; _page = 1; await ReadAsync(token);
    });
}
public sealed record CountDocumentRow(CountDocumentDto Source, string WarehouseName)
{
    public string Status => Source.PostedAt is null ? "پیش‌نویس" : "قطعی";
    public string Action => Source.PostedAt is null ? "ادامه شمارش" : "مشاهده سند";
    public string Count => StocktakingViewModel.Number(Source.Lines.Length);
    public string Date => Source.PostedAt is {} at ? PersianDigits.ToFa(new PersianCalendar().GetYear(at.LocalDateTime) + "/" + new PersianCalendar().GetMonth(at.LocalDateTime) + "/" + new PersianCalendar().GetDayOfMonth(at.LocalDateTime)) : "—";
}
public sealed partial class CountEditorRow : ObservableObject
{
    public CountReviewRowDto Source { get; private set; }
    private string _originalQuantity, _originalReason, _originalCost;
    [ObservableProperty] private string quantity;
    [ObservableProperty] private string reason;
    [ObservableProperty] private string cost;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ShowOther))] private string selectedReason = "علت تعیین نشده";
    public IReadOnlyList<string> Reasons { get; } = ["علت تعیین نشده", "شکستگی", "مفقودی", "ضایعات", "انقضای تاریخ مصرف", "سایر"];
    public CountEditorRow(CountReviewRowDto source, CountLineDto? line)
    {
        Source = source; quantity = _originalQuantity = source.Counted is null ? "" : StocktakingViewModel.Number(source.Counted);
        var savedReason = line?.Input.ShortageReason ?? "";
        selectedReason = string.IsNullOrWhiteSpace(savedReason) ? Reasons[0] : Reasons.Contains(savedReason) ? savedReason : "سایر";
        reason = savedReason.StartsWith("سایر: ", StringComparison.Ordinal) ? savedReason[6..] : selectedReason == "سایر" && savedReason != "سایر" ? savedReason : "";
        _originalReason = CombinedReason ?? ""; cost = _originalCost = line?.Input.SurplusUnitCostTomans is {} amount ? StocktakingViewModel.Number(amount) : "";
    }
    public bool QuantityChanged => Quantity != _originalQuantity;
    public bool Dirty => QuantityChanged || (CombinedReason ?? "") != _originalReason || Cost != _originalCost;
    private string? CombinedReason => SelectedReason == Reasons[0] ? null : SelectedReason == "سایر" ? string.IsNullOrWhiteSpace(Reason) ? null : $"سایر: {Reason.Trim()}" : SelectedReason;
    public bool ShowReason => Source.Difference < 0;
    public bool ShowOther => ShowReason && SelectedReason == "سایر";
    public bool ShowCost => Source.Difference > 0;
    public void ApplyReview(CountReviewRowDto value)
    {
        Source = value;
        foreach (var property in new[] { nameof(Source), nameof(Recorded), nameof(Effective), nameof(Difference), nameof(Hint), nameof(ShowReason), nameof(ShowOther), nameof(ShowCost) }) OnPropertyChanged(property);
    }
    public string Unit => Source.Unit.ToString() == "Counted" ? "عدد" : "میلی‌لیتر";
    public string Recorded => StocktakingViewModel.Number(Source.Recorded);
    public string Effective => StocktakingViewModel.Number(Source.Effective);
    public string Difference => StocktakingViewModel.Number(Source.Difference);
    public string Hint => Source.RequiresReview ? "بازشماری لازم" : Source.RequiresReason ? "علت کسری لازم" : Source.RequiresCost ? "بهای اضافه لازم" : "";
    public CountLineInputDto Input() => new(Source.ProductId, StocktakingViewModel.Parse(Quantity), CombinedReason, string.IsNullOrWhiteSpace(Cost) ? null : StocktakingViewModel.Parse(Cost), QuantityChanged ? Source.CurrentCursor : null);
    public void MarkSaved() { _originalQuantity = Quantity; _originalReason = CombinedReason ?? ""; _originalCost = Cost; }
}
public sealed record PostedCountRow(string Name, CountLineDto Line)
{
    public string Quantity => StocktakingViewModel.Number(Line.Input.Quantity);
    public string Cost => StocktakingViewModel.Number(Line.Input.SurplusUnitCostTomans);
    public string Movement => Line.MovementId is null ? "ندارد" : "دارد";
}
