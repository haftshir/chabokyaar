using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Chabokyaar.UI.Helpers;

/// <summary>
/// ObservableCollection با قابلیت AddRange. این کلاس از فرستادن هزاران event
/// (CollectionChanged) در هنگام لود لیست جلوگیری می‌کند و UI را فریز نمی‌کند.
/// </summary>
public class RangeObservableCollection<T> : ObservableCollection<T>
{
    private bool _suppressNotification;

    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        if (_suppressNotification) return;
        base.OnCollectionChanged(e);
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        if (_suppressNotification) return;
        base.OnPropertyChanged(e);
    }

    public void AddRange(IEnumerable<T> list)
    {
        if (list == null) throw new ArgumentNullException(nameof(list));
        _suppressNotification = true;
        foreach (T item in list)
        {
            Add(item);
        }
        _suppressNotification = false;
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    public void ReplaceRange(IEnumerable<T> list)
    {
        if (list == null) throw new ArgumentNullException(nameof(list));
        _suppressNotification = true;
        ClearItems();
        foreach (T item in list)
        {
            Add(item);
        }
        _suppressNotification = false;
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
