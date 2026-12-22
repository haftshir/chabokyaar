using Chabokyaar.Application.Common;
using Chabokyaar.Application.Modules.Catalog.DTOs;
using Chabokyaar.Application.Modules.Catalog.Queries;
using Chabokyaar.UI.Services;
using Chabokyaar.UI.Helpers;
using Chabokyaar.UI.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace Chabokyaar.UI.ViewModels.Inventory;
public partial class ReferenceSelectorViewModel : PageViewModelBase
{
    private readonly InitialStockSession? _session;
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(280));
    private int _page = 1, _total;
    [ObservableProperty] private string search = "";
    [ObservableProperty] private IReadOnlyList<ReferenceTile> results = [];
    [ObservableProperty] private ReferenceTile? selectedTile;
    public ReferenceFragranceDto? Selected { get; private set; }
    [ObservableProperty] private string pageLabel = "";
    public bool ManualSelected { get; private set; }
    private bool _disposed;
    public event Action? CloseRequested;
    public ReferenceSelectorViewModel() { }
    public ReferenceSelectorViewModel(InitialStockSession session) { _session = session; }
    partial void OnSearchChanged(string value) { _page = 1; _debouncer.Invoke(() => { if (!_disposed) _ = ReloadAsync(); }); }
    [RelayCommand] public Task ReloadAsync() => RunSafeAsync(async token =>
    {
        if (_session is null) return;
        var data = await _session.Query<SearchReferenceFragrancesQuery, PagedResult<ReferenceFragranceDto>>(new(Search, _page), token);
        var tiles = new List<ReferenceTile>();
        foreach (var item in data.Items)
        {
            ImageSource? image = null;
            if (item.ImageKey is { Length: > 0 } key)
            {
                try
                {
                    var bytes = await _session.Query<GetCatalogImageQuery, byte[]?>(new(key), token);
                    if (bytes is { Length: > 0 })
                    {
                        using var stream = new MemoryStream(bytes);
                        var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad; bitmap.StreamSource = stream; bitmap.EndInit(); bitmap.Freeze(); image = bitmap;
                    }
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception error) { System.Diagnostics.Trace.TraceWarning(error.Message); }
            }
            tiles.Add(new(item, image));
        }
        token.ThrowIfCancellationRequested();
        Results = tiles; _total = data.TotalCount; IsEmpty = Results.Count == 0;
        PageLabel = $"صفحه {PersianDigits.FormatNumber(_page)}";
    }, "جستجو انجام نشد.", "دوباره تلاش کنید.");
    [RelayCommand] private Task NextAsync() { if (_page * 20 < _total) _page++; return ReloadAsync(); }
    [RelayCommand] private Task PreviousAsync() { if (_page > 1) _page--; return ReloadAsync(); }
    [RelayCommand] private Task ChooseAsync() => RunSafeAsync(async token =>
    {
        if (_session is null || SelectedTile is null) return;
        var detail = await _session.Query<GetReferenceFragranceDetailsQuery, ReferenceFragranceDetailsDto?>(new(SelectedTile.Source.Id), token);
        if (detail is null) { Error = new("مرجع پیدا نشد.", "اطلاعات در دسترس نیست.", "تلاش مجدد"); return; }
        Selected = detail.Summary; CloseRequested?.Invoke();
    }, "خواندن مرجع ناموفق بود.", "دوباره تلاش کنید.");
    [RelayCommand] private void ChooseManual() { ManualSelected = true; CloseRequested?.Invoke(); }
    public override void Dispose() { _disposed = true; base.Dispose(); }
}
public sealed record ReferenceTile(ReferenceFragranceDto Source, ImageSource? Image)
{
    public string Name => Source.Name;
    public string Brand => Source.Brand;
}
