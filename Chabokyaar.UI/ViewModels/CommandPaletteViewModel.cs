using System.Collections.ObjectModel;
using Chabokyaar.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Chabokyaar.UI.ViewModels;

public partial class CommandPaletteViewModel : ObservableObject
{
    private readonly CommandPaletteService _service;

    [ObservableProperty] private string searchText = "";
    [ObservableProperty] private int selectedIndex;

    public ObservableCollection<CommandItem> Results { get; } = new();
    public bool HasResults => Results.Count > 0;
    public bool IsEmpty => Results.Count == 0;

    // برای بستن پالت از داخل View
    public Action? OnCloseRequested { get; set; }

    // برای Design-Time
    public CommandPaletteViewModel()
    {
        _service = new CommandPaletteService();
        Refresh();
    }

    public CommandPaletteViewModel(CommandPaletteService service)
    {
        _service = service;
        Refresh();
    }

    partial void OnSearchTextChanged(string value) => Refresh();

    private void Refresh()
    {
        var matches = _service.Search(SearchText, max: 20);
        Results.Clear();
        foreach (var m in matches) Results.Add(m);
        SelectedIndex = 0;
        OnPropertyChanged(nameof(HasResults));
        OnPropertyChanged(nameof(IsEmpty));
    }

    [RelayCommand]
    public async Task ExecuteSelectedAsync()
    {
        if (SelectedIndex < 0 || SelectedIndex >= Results.Count) return;
        var item = Results[SelectedIndex];
        if (item.Execute is null) return;
        
        // بستن پالت قبل از اجرا
        OnCloseRequested?.Invoke();
        
        await item.Execute();
    }

    [RelayCommand]
    private void MoveUp()
    {
        if (SelectedIndex > 0) SelectedIndex--;
    }

    [RelayCommand]
    private void MoveDown()
    {
        if (SelectedIndex < Results.Count - 1) SelectedIndex++;
    }
}
