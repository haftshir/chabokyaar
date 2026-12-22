using System.Collections.Immutable;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.Commands;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.Inventory.Enums;

namespace Chabokyaar.UI.ViewModels.Inventory;

public enum StockEditorMode { Transfer, Loss, Threshold, Status }

public partial class StockOperationViewModel : PageViewModelBase
{
    private readonly InitialStockSession _session;
    private readonly Guid _documentId = Guid.NewGuid();
    public StockEditorMode Mode { get; }
    public bool IsTransfer => Mode == StockEditorMode.Transfer;
    public bool IsLoss => Mode == StockEditorMode.Loss;
    public bool IsThreshold => Mode == StockEditorMode.Threshold;
    public bool IsStatus => Mode == StockEditorMode.Status;
    public bool CanChooseSource { get; }
    public string Title => Mode switch { StockEditorMode.Transfer => "انتقال موجودی", StockEditorMode.Loss => "ثبت ضایعات", StockEditorMode.Threshold => "تنظیم آستانه", _ => "تغییر وضعیت کالا" };
    public IReadOnlyList<WarehouseDto> Warehouses { get; }
    public IReadOnlyList<StockOperationLine> Lines { get; }
    [ObservableProperty] private WarehouseDto? source;
    [ObservableProperty] private WarehouseDto? destination;
    [ObservableProperty] private bool ready;
    public event Action? Completed;
    public StockOperationViewModel(InitialStockSession session, StockEditorMode mode, IReadOnlyList<InventoryRow> rows, IReadOnlyList<WarehouseDto> warehouses, WarehouseDto? warehouse)
    {
        _session = session; Mode = mode; Warehouses = warehouses; source = warehouse; CanChooseSource = warehouse is null;
        Lines = rows.Select(row => new StockOperationLine(row, warehouse, mode == StockEditorMode.Status && rows.Count == 1)).ToArray();
    }
    partial void OnSourceChanged(WarehouseDto? value) { if (IsTransfer) _ = LoadAsync(); }
    [RelayCommand] public Task LoadAsync() => RunSafeAsync(async token =>
    {
        Ready = false;
        foreach (var line in Lines)
        {
            if (IsThreshold)
            {
                var result = await _session.Query<GetStockThresholdQuery, InventoryResult<StockThresholdDto>>(new(line.Id), token);
                if (result.Error is not null || result.Value is null) { Fail(result.Error ?? new("UI", "اطلاعات آستانه دریافت نشد."), result.Line); return; }
                token.ThrowIfCancellationRequested();
                line.ApplyThreshold(result.Value);
            }
            if (IsTransfer && Source is not null)
            {
                var result = await _session.Query<GetInventoryBalancesQuery, InventoryResult<PagedResult<InventoryBalanceDto>>>(new(Source.Id, line.Id), token);
                if (result.Error is not null || result.Value is null) { Fail(result.Error ?? new("UI", "مانده دریافت نشد."), result.Line); return; }
                token.ThrowIfCancellationRequested();
                line.Balance = PersianDigits.ToFa(result.Value.Items.Sum(item => item.Quantity).ToString("#,##0.###")) + " " + line.Unit;
            }
        }
        Ready = true;
    }, "دریافت اطلاعات ناموفق بود.", "تلاش مجدد");

    private bool Fail(AppError? error, int? index)
    {
        if (error is null) return false;
        if (index is int number && number > 0 && number <= Lines.Count) Lines[number - 1].Error = error.Message;
        Error = new("عملیات انجام نشد.", error.Message, error.ActionHint ?? "اطلاعات را اصلاح و دوباره تلاش کنید.");
        return true;
    }
    [RelayCommand] private Task SaveAsync() => RunSafeAsync(async token =>
    {
        if (!Ready) return;
        foreach (var line in Lines) line.Error = "";
        foreach (var line in Lines)
        {
            if ((IsTransfer || IsLoss || (IsThreshold && line.UseCustom)) &&
                !decimal.TryParse(PersianDigits.ToEn(line.Quantity.Replace("٬", "").Replace(",", "")), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out _))
            { line.Error = "مقدار معتبر وارد کنید."; Fail(new("UI", line.Error), null); return; }
        }
        if (IsTransfer || IsLoss)
        {
            InventoryResult<StockDocumentDto> draft;
            if (IsTransfer)
            {
                if (Source is null || Destination is null || Source.Id == Destination.Id) { Fail(new("UI", "مبدأ و مقصد متفاوت را انتخاب کنید."), null); return; }
                draft = await _session.Command<SaveGroupTransferDraftCommand, InventoryResult<StockDocumentDto>>(new(_documentId, Source.Id, Destination.Id, Lines.Select(line => new TransferQuantityDto(line.Id, VariantEditor.Parse(line.Quantity) ?? 0)).ToImmutableArray()), token);
            }
            else
                draft = await _session.Command<SaveStockDraftCommand, InventoryResult<StockDocumentDto>>(new(_documentId, StockOperation.Loss, Lines.Select(line => new StockLineInputDto(line.Id, VariantEditor.Parse(line.Quantity) ?? 0, line.Warehouse?.Id, LossReason: line.Reason?.Value, Description: line.Description)).ToImmutableArray()), token);
            if (draft.Error?.Code != "INV.ALREADY_POSTED" && Fail(draft.Error, draft.Line)) return;
            var result = await _session.Command<PostStockDocumentCommand, InventoryResult<StockDocumentDto>>(new(_documentId), token);
            if (Fail(result.Error, result.Line)) return;
        }
        else if (IsThreshold)
        {
            foreach (var line in Lines)
                if (line.UseCustom && VariantEditor.Parse(line.Quantity) is null) { line.Error = "مقدار آستانه را وارد کنید."; Fail(new("UI", line.Error), null); return; }
            var result = await _session.Command<SetGroupStockThresholdCommand, InventoryResult<IReadOnlyList<StockThresholdDto>>>(new(Lines.Select(line => new StockThresholdInputDto(line.Id, line.UseCustom ? VariantEditor.Parse(line.Quantity) : null, line.Enabled)).ToImmutableArray()), token);
            if (Fail(result.Error, result.Line)) return;
        }
        else
        {
            var result = await _session.Command<SetGroupCatalogItemsActiveCommand, InventoryResult<IReadOnlyList<CatalogItemDto>>>(new(Lines.Select(line => new CatalogItemActiveInputDto(line.Id, line.Enabled)).ToImmutableArray()), token);
            if (Fail(result.Error, result.Line)) return;
        }
        Completed?.Invoke();
    }, "نتیجه عملیات مشخص نشد.", "دوباره تلاش کنید.");
}

public sealed record LossOption(StockLossReason Value, string Name);
public partial class StockOperationLine : ObservableObject
{
    public Guid Id { get; }
    public string Name { get; }
    public string Unit { get; }
    [ObservableProperty] private string quantity = "";
    [ObservableProperty] private string balance = "";
    [ObservableProperty] private WarehouseDto? warehouse;
    [ObservableProperty] private LossOption? reason;
    [ObservableProperty] private string description = "";
    [ObservableProperty] private bool enabled;
    [ObservableProperty] private bool useCustom;
    [ObservableProperty] private string error = "";
    public IReadOnlyList<LossOption> Reasons { get; } = [new(StockLossReason.Breakage, "شکستگی"), new(StockLossReason.Missing, "مفقودی"), new(StockLossReason.Waste, "ضایعات"), new(StockLossReason.Expired, "انقضا"), new(StockLossReason.Other, "سایر")];
    public StockOperationLine(InventoryRow row, WarehouseDto? selected, bool toggle)
    { Id = row.Source.Item.Id; Name = row.Name; Unit = row.Unit; warehouse = selected; enabled = toggle ? !row.Source.Item.IsActive : row.Source.Item.IsActive; }
    public void ApplyThreshold(StockThresholdDto value)
    {
        static string Format(decimal? number) => number is null ? "—" : PersianDigits.ToFa(number.Value.ToString("#,##0.###"));
        Balance = $"مجموع: {Format(value.TotalQuantity)} | پیش‌فرض: {Format(value.DefaultQuantity)} | مؤثر: {Format(value.EffectiveQuantity)} | منبع: " + (value.Source switch { ThresholdSource.Unit => "واحد", ThresholdSource.Category => "دسته", ThresholdSource.Custom => "دستی", _ => "ندارد" });
        UseCustom = value.CustomQuantity is not null; Quantity = value.CustomQuantity is null ? "" : Format(value.CustomQuantity); Enabled = value.IsEnabled;
    }
}
