using System.Collections.ObjectModel;
using System.Collections.Immutable;
using System.Globalization;
using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Queries;
using Chabokyaar.Application.Modules.Inventory.Commands;
using Chabokyaar.Application.Modules.Inventory.DTOs;
using Chabokyaar.Application.Modules.Inventory.Queries;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.ViewModels.Base;
using Chabokyaar.UI.Views.Inventory;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Core.Catalog.ValueObjects;
using System.Windows;
namespace Chabokyaar.UI.ViewModels.Inventory;

public partial class InitialStockCardViewModel : PageViewModelBase, IDirtyState
{
    private readonly InitialStockSession? _session;
    private readonly Guid _cardId;
    [ObservableProperty] private string name = "";
    [ObservableProperty] private string brand = "";
    [ObservableProperty] private string model = "";
    [ObservableProperty] private long? referenceId;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(NextLabel))] private bool stockStep;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ShowManualFields))] private bool manualMode;
    [ObservableProperty] private string referenceSearch = "";
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ReferenceButtonLabel))] private string referenceSummary = "";
    public string ReferenceButtonLabel => string.IsNullOrWhiteSpace(ReferenceSummary) ? "جست‌وجوی نام یا برند…" : $"✓ {ReferenceSummary} — تغییر انتخاب";
    public string NextLabel => StockStep ? "تأیید و ذخیره کارت" : "ادامه به موجودی";
    [ObservableProperty] private IReadOnlyList<CatalogCategoryDto> categories = [];
    public IReadOnlyList<CatalogCategoryDto> DeodorantCategories => Categories.Where(item => item.Name.StartsWith("دئودورانت")).ToArray();
    [ObservableProperty] private IReadOnlyList<WarehouseDto> warehouses = [];
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(ShowManualFields), nameof(ShowReferenceSection))] private VariantEditor? selectedVariant;
    public bool ShowReferenceSection => SelectedVariant is { } item && (item.IsPerfume || item.IsEssence);
    public bool ShowManualFields => ManualMode || !ShowReferenceSection;
    private void VariantChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(VariantEditor.Type)) { OnPropertyChanged(nameof(ShowReferenceSection)); OnPropertyChanged(nameof(ShowManualFields)); }
    }
    partial void OnSelectedVariantChanged(VariantEditor? oldValue, VariantEditor? newValue)
    {
        if (oldValue is not null) oldValue.PropertyChanged -= VariantChanged;
        if (newValue is not null) newValue.PropertyChanged += VariantChanged;
    }
    public ObservableCollection<VariantEditor> Variants { get; } = [];
    public bool HasUnsavedChanges => !Saved;
    public string UnsavedChangesDescription => "ورودی‌های تأییدنشده فرم از دست می‌روند.";
    public bool Saved { get; private set; }
    public bool OpeningPosted { get; private set; }
    public event Action? CloseRequested;
    public InitialStockCardViewModel() : this(null, null) { }
    public InitialStockCardViewModel(InitialStockSession? session, InitialStockCardDto? card)
    {
        _session = session; _cardId = card?.Id ?? Guid.NewGuid();
        if (card is not null) {
            Name = card.Profile.Name; Brand = card.Profile.Brand; Model = card.Profile.Model ?? ""; ReferenceId = card.Profile.ReferenceId;
            foreach (var variant in card.Variants) Variants.Add(new(variant));
            ManualMode = ReferenceId is null;
            ReferenceSummary = $"{Name} — {Brand}";
        }
        else Variants.Add(new());
        SelectedVariant = Variants.FirstOrDefault();
    }
    [RelayCommand] public Task LoadAsync() => RunSafeAsync(async token =>
    {
        if (_session is null) return;
        var all = await _session.Query<GetCatalogCategoriesQuery, IReadOnlyList<CatalogCategoryDto>>(new(), token);
        Categories = all.Where(category => !all.Any(child => child.ParentId == category.Id)).ToArray();
        OnPropertyChanged(nameof(DeodorantCategories));
        var result = await _session.Query<GetWarehousesQuery, InventoryResult<IReadOnlyList<WarehouseDto>>>(new(ActiveOnly: true), token);
        if (result.Error is not null) { Error = new("خواندن انبارها", result.Error.Message, "تلاش مجدد"); return; }
        Warehouses = result.Value ?? [];
        foreach (var variant in Variants) { variant.AttachWarehouses(Warehouses); variant.RestoreType(Categories); }
    }, "خواندن اطلاعات فرم انجام نشد.", "تلاش مجدد");
    [RelayCommand] private void AddVariant() { var variant = new VariantEditor { Type = SelectedVariant?.Type ?? VariantEditor.TypeNames[0] }; variant.AttachWarehouses(Warehouses); Variants.Add(variant); SelectedVariant = variant; }
    [RelayCommand] private void AddEssence() { var variant = new VariantEditor { Type = VariantEditor.TypeNames[1] }; variant.AttachWarehouses(Warehouses); Variants.Add(variant); SelectedVariant = variant; }
    [RelayCommand] private void SelectType(string type)
    {
        if (SelectedVariant is not { } variant) return;
        if (variant.Type != type) { variant.Type = type; variant.CategoryId = Guid.Empty; }
    }
    [RelayCommand] private void SelectVariant(VariantEditor variant) => SelectedVariant = variant;
    [RelayCommand] private void DeleteVariant(VariantEditor variant)
    {
        if (Variants.Count <= 1) return;
        Variants.Remove(variant);
        if (SelectedVariant == variant) SelectedVariant = Variants.FirstOrDefault();
    }
    [RelayCommand] private void Cancel() => CancelRequested?.Invoke();
    public event Action? CancelRequested;
    [RelayCommand] private Task AdvanceAsync() => StockStep ? SaveAsync() : NextAsync();
    [RelayCommand] private void AddAllocation(VariantEditor variant) => EditAllocation(variant, null);
    [RelayCommand] private void EditStockAllocation(AllocationEditor allocation)
    {
        var variant = Variants.FirstOrDefault(item => item.Allocations.Contains(allocation));
        if (variant is not null) EditAllocation(variant, allocation);
    }
    [RelayCommand] private void RemoveAllocation(AllocationEditor allocation)
    {
        var variant = Variants.FirstOrDefault(item => item.Allocations.Contains(allocation));
        if (variant is not null) { variant.Allocations.Remove(allocation); variant.RefreshTotal(); }
    }
    private void EditAllocation(VariantEditor variant, AllocationEditor? existing)
    {
        var choices = Warehouses.Where(warehouse => warehouse.Id == existing?.WarehouseId || !variant.Allocations.Any(row => row.WarehouseId == warehouse.Id)).ToArray();
        using var vm = new WarehouseAllocationViewModel(choices, variant.UnitLabel, variant.Title, existing);
        var window = new WarehouseAllocationWindow { DataContext = vm, Owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(item => item.IsActive) };
        if (window.ShowDialog() != true || vm.Result is not { } result) return;
        if (existing is not null) variant.Allocations.Remove(existing);
        variant.Allocations.Add(result);
        variant.RefreshTotal();
    }
    [RelayCommand] private void RemoveVariant() { if (SelectedVariant is { } variant && Variants.Count > 1) { Variants.Remove(variant); SelectedVariant = Variants.FirstOrDefault(); } }
    [RelayCommand] private void Manual() { ReferenceId = null; ManualMode = true; ReferenceSummary = ""; }
    [RelayCommand] private void SelectReference()
    {
        if (_session is null) return;
        using var vm = new ReferenceSelectorViewModel(_session) { Search = ReferenceSearch };
        var window = new ReferenceSelectorWindow { DataContext = vm, Owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive) };
        var accepted = window.ShowDialog() == true;
        ReferenceSearch = vm.Search;
        if (accepted && vm.ManualSelected) { Manual(); return; }
        if (accepted && vm.Selected is { } selected) { ReferenceId = selected.Id; Name = selected.Name; Brand = selected.Brand; ReferenceSummary = $"{Name} — {Brand}"; ManualMode = false; }
    }
    private InitialStockCardDto CreateCard(bool withStock) => new(_cardId, new(ReferenceId, Name, Brand, string.IsNullOrWhiteSpace(Model) ? null : Model),
        Variants.Select(variant => variant.ToDto(withStock)).ToImmutableArray());
    [RelayCommand] private Task NextAsync() => RunSafeAsync(async token =>
    {
        if (_session is null) return;
        foreach (var variant in Variants)
        {
            variant.Title = Name;
            var categoryName = variant.Type switch { "اسانس" => "عطر گرمی", "مام / رول" => "مام", _ => variant.Type };
            if (!variant.IsDeodorant) variant.CategoryId = Categories.FirstOrDefault(category => category.Name == categoryName)?.Id ?? Guid.Empty;
            if (variant.CategoryId == Guid.Empty) { Error = new("دسته محصول مشخص نیست.", variant.Type, "نوع محصول یا زیرنوع دئودورانت را بررسی کنید."); return; }
        }
        var card = CreateCard(false);
        var result = await _session.Query<CheckInitialStockCardQuery, InventoryResult<IReadOnlyList<InitialStockDuplicateDto>>>(new(card), token);
        if (result.Error is not null) { Error = new("مشخصات قلم معتبر نیست.", result.Error.Message, "اصلاح مشخصات"); return; }
        foreach (var duplicate in result.Value ?? [])
        {
            var variant = Variants.First(item => item.Id == duplicate.VariantId);
            if (!duplicate.IsActive) { Error = new("قلم بایگانی شده است.", variant.Title, "قلم را از فرم حذف کنید."); return; }
            using var vm = new ExistingOpeningViewModel(_session, duplicate.ExistingItemId, variant.Title, Warehouses);
            var dialog = new ExistingOpeningWindow { DataContext = vm, Owner = System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive) };
            if (dialog.ShowDialog() == true) { OpeningPosted = true; Variants.Remove(variant); }
            else { Error = new("افتتاحیه لغو شد.", variant.Title, "برای ادامه قلم را حذف یا دوباره بررسی کنید."); return; }
        }
        SelectedVariant = Variants.FirstOrDefault();
        if (Variants.Count == 0) { Saved = true; CloseRequested?.Invoke(); return; }
        StockStep = true;
    }, "بررسی مشخصات انجام نشد.", "مشخصات را بررسی کنید.");
    [RelayCommand] private void Back() => StockStep = false;
    [RelayCommand] private Task SaveAsync() => RunSafeAsync(async token =>
    {
        if (_session is null) return;
        var result = await _session.Command<SaveInitialStockCardCommand, InventoryResult<InitialStockDraftDto>>(new(_session.BatchId, CreateCard(true)), token);
        if (result.Error is not null) { Error = new("کارت ذخیره نشد.", result.Error.Message, "اصلاح کارت و تلاش مجدد"); return; }
        Saved = true; CloseRequested?.Invoke();
    }, "کارت ذخیره نشد.", "مقدار و قیمت‌ها را بررسی کنید.");
}
public sealed partial class VariantEditor : ObservableObject
{
    public Guid Id { get; }
    public static readonly string[] TypeNames = ["ادکلن", "اسانس", "شیشه", "فیکساتور", "اسپری", "دئودورانت", "بادی اسپلش", "مام / رول"];
    public IReadOnlyList<string> Types => TypeNames;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPerfume), nameof(IsEssence), nameof(IsBottle), nameof(IsFixative), nameof(IsGeneral), nameof(IsDeodorant), nameof(HasVolume), nameof(UnitLabel), nameof(VolumeLabel), nameof(PurchaseLabel), nameof(ReplacementLabel), nameof(Summary))]
    private string type = TypeNames[0];
    public bool IsPerfume => Type == TypeNames[0];
    public bool IsEssence => Type == TypeNames[1];
    public bool IsBottle => Type == TypeNames[2];
    public bool IsFixative => Type == TypeNames[3];
    public bool IsDeodorant => Type == TypeNames[5];
    public bool IsGeneral => !IsPerfume && !IsEssence && !IsBottle && !IsFixative;
    public bool HasVolume => IsPerfume || IsBottle || IsGeneral;
    public string UnitLabel => IsEssence || IsFixative ? "میلی‌لیتر" : "عدد";
    public string VolumeLabel => IsBottle ? "حجم ظرف (میلی‌لیتر)" : "حجم (میلی‌لیتر)";
    public string PurchaseLabel => $"بهای خرید هر {UnitLabel} (تومان)";
    public string ReplacementLabel => $"قیمت جایگزینی هر {UnitLabel} (تومان)";
    public string Summary => $"{Type} · {Title}";
    public string TotalLabel => PersianDigits.ToFa(Allocations.Sum(row => Parse(row.Quantity) ?? 0).ToString("#,##0.###", CultureInfo.InvariantCulture));
    public bool HasAllocations => Allocations.Count > 0;
    public void RefreshTotal() { OnPropertyChanged(nameof(TotalLabel)); OnPropertyChanged(nameof(HasAllocations)); }
    public void RestoreType(IReadOnlyList<CatalogCategoryDto> categories)
    {
        if (!IsGeneral) return;
        var category = categories.FirstOrDefault(item => item.Id == CategoryId);
        if (category is not null)
            Type = TypeNames.Skip(4).FirstOrDefault(item => category.Name.Contains(item.Split(' ')[0])) ?? Type;
    }
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(Summary))] private string title = "";
    [ObservableProperty] private Guid categoryId;
    [ObservableProperty] private string volume = "";
    [ObservableProperty] private string quality = "";
    [ObservableProperty] private string scent = "";
    [ObservableProperty] private string packageType = "";
    [ObservableProperty] private string fixativeType = "";
    [ObservableProperty] private string barcode = "";
    [ObservableProperty] private bool original = true;
    [ObservableProperty] private string purchase = "";
    [ObservableProperty] private string replacement = "";
    public ObservableCollection<AllocationEditor> Allocations { get; } = [];
    public VariantEditor() { Id = Guid.NewGuid(); }
    public VariantEditor(InitialStockVariantDto dto)
    {
        Id = dto.Item.Id; Title = dto.Item.Title; CategoryId = dto.Item.CategoryId;
        Type = dto.Item.Kind switch { CatalogItemKind.Perfume => TypeNames[0], CatalogItemKind.Essence => TypeNames[1], CatalogItemKind.Bottle => TypeNames[2], CatalogItemKind.Fixative => TypeNames[3], _ => TypeNames[4] };
        Volume = Format(dto.Item.VolumeMl); Quality = dto.Item.Quality ?? ""; Scent = dto.Item.Scent ?? ""; PackageType = dto.Item.PackageType ?? ""; FixativeType = dto.Item.FixativeType ?? ""; Barcode = dto.Item.Barcode ?? "";
        Original = dto.Item.Edition != PerfumeEdition.Company; Purchase = Format(dto.PurchasePriceRials / 10m); Replacement = Format(dto.ReplacementPriceRials / 10m);
        foreach (var allocation in dto.Allocations) Allocations.Add(new(allocation.WarehouseId, "", Format(allocation.Quantity)));
    }
    public void AttachWarehouses(IReadOnlyList<WarehouseDto> warehouses)
    {
        foreach (var warehouse in warehouses) {
            var row = Allocations.FirstOrDefault(row => row.WarehouseId == warehouse.Id);
            if (row is not null) row.Name = warehouse.Name;
        }
    }
    public InitialStockVariantDto ToDto(bool withStock)
    {
        var kind = Type switch { "ادکلن" => CatalogItemKind.Perfume, "اسانس" => CatalogItemKind.Essence, "شیشه" => CatalogItemKind.Bottle, "فیکساتور" => CatalogItemKind.Fixative, _ => CatalogItemKind.Other };
        var item = new CatalogVariantInputDto(Id, Title, CategoryId, kind, HasVolume ? Parse(Volume) : null, kind == CatalogItemKind.Perfume ? Original ? PerfumeEdition.Original : PerfumeEdition.Company : null,
            IsEssence ? Empty(Quality) : null, IsGeneral ? Empty(Scent) : null, IsGeneral ? Empty(PackageType) : null, IsFixative ? Empty(FixativeType) : null, Empty(Barcode));
        return new(item, withStock ? Parse(Purchase) * 10m : null, withStock ? Parse(Replacement) * 10m : null,
            withStock ? Allocations.Where(row => !string.IsNullOrWhiteSpace(row.Quantity)).Select(row => new OpeningAllocationDto(row.WarehouseId, Parse(row.Quantity) ?? 0)).ToImmutableArray() : []);
    }
    internal static string? Empty(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
    internal static string Format(decimal? number) => number is { } value ? PersianDigits.ToFa(value.ToString("0.###", CultureInfo.InvariantCulture)) : "";
    internal static decimal? Parse(string text) => string.IsNullOrWhiteSpace(text) ? null : decimal.Parse(PersianDigits.ToEn(text.Replace("٬", "").Replace(",", "")), CultureInfo.InvariantCulture);
}
public sealed partial class AllocationEditor(Guid warehouseId, string name, string quantity) : ObservableObject
{
    public Guid WarehouseId { get; } = warehouseId;
    [ObservableProperty] private string name = name;
    [ObservableProperty] private string quantity = quantity;
}
