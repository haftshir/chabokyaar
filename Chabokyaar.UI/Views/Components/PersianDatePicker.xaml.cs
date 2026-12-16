using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Chabokyaar.UI.Helpers;

namespace Chabokyaar.UI.Views.Components
{
    public partial class PersianDatePicker : UserControl
    {
        private readonly PersianCalendar _pc = new PersianCalendar();
        private DateTime _currentDisplayDate = DateTime.Today;
        private ObservableCollection<CalendarDayItem> _days = new();
        private Window? _hostWindow;

        public static readonly DependencyProperty SelectedDateProperty =
            DependencyProperty.Register("SelectedDate", typeof(DateTime?), typeof(PersianDatePicker),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedDateChanged));

        public DateTime? SelectedDate
        {
            get => (DateTime?)GetValue(SelectedDateProperty);
            set => SetValue(SelectedDateProperty, value);
        }

        public PersianDatePicker()
        {
            InitializeComponent();
            UpdateText();

            // 🔑 پاپ‌آپ رو خودمون مدیریت می‌کنیم
            PART_Popup.StaysOpen = true;

            _currentDisplayDate = SelectedDate ?? DateTime.Today;
            RefreshCalendar();

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        // ---------- مدیریت باز/بسته شدن ----------

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            var window = Window.GetWindow(this);
            if (window == null || window == _hostWindow) return;

            if (_hostWindow != null)
                _hostWindow.PreviewMouseDown -= OnHostWindowPreviewMouseDown;

            _hostWindow = window;
            _hostWindow.PreviewMouseDown += OnHostWindowPreviewMouseDown;
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (_hostWindow != null)
            {
                _hostWindow.PreviewMouseDown -= OnHostWindowPreviewMouseDown;
                _hostWindow = null;
            }
            PART_Popup.IsOpen = false;
        }

        private void OnHostWindowPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!PART_Popup.IsOpen) return;

            // کلیک روی خود input → بذار OnInputMouseDown خودش toggle کنه
            if (InputBorder.IsMouseOver) return;

            // کلیک از داخل پاپ‌آپ اومده؟ → نبند
            if (e.OriginalSource is DependencyObject src &&
                PART_Popup.Child is DependencyObject popupRoot &&
                IsAncestorOrSelf(src, popupRoot))
                return;

            PART_Popup.IsOpen = false;
        }

        private static bool IsAncestorOrSelf(DependencyObject? descendant, DependencyObject ancestor)
        {
            var current = descendant;
            while (current != null)
            {
                if (ReferenceEquals(current, ancestor)) return true;
                current = (current is Visual || current is System.Windows.Media.Media3D.Visual3D)
                    ? VisualTreeHelper.GetParent(current)
                    : LogicalTreeHelper.GetParent(current);
            }
            return false;
        }

        // ---------- تغییر مقدار ----------

        private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PersianDatePicker picker)
            {
                picker.UpdateText();
                picker._currentDisplayDate = picker.SelectedDate ?? DateTime.Today;

                // 🔑 تغییر ItemsSource رو به بعد از اتمام کلیک موکول می‌کنیم
                picker.Dispatcher.BeginInvoke(new Action(picker.RefreshCalendar), DispatcherPriority.Background);
            }
        }

        private void UpdateText()
        {
            if (SelectedDate.HasValue)
            {
                var date = SelectedDate.Value;
                int y = _pc.GetYear(date);
                int m = _pc.GetMonth(date);
                int d = _pc.GetDayOfMonth(date);

                string yStr = PersianDigits.ToFa(y.ToString());
                string mStr = PersianDigits.ToFa(m.ToString());
                string dStr = PersianDigits.ToFa(d.ToString());

                if (mStr.Length == 1) mStr = "۰" + mStr;
                if (dStr.Length == 1) dStr = "۰" + dStr;

                DateTextBlock.Text = $"{yStr}/{mStr}/{dStr}";
                DateTextBlock.SetResourceReference(TextBlock.ForegroundProperty, "Text");
            }
            else
            {
                DateTextBlock.Text = "انتخاب تاریخ...";
                DateTextBlock.SetResourceReference(TextBlock.ForegroundProperty, "Text3");
            }
        }

        private void RefreshCalendar()
        {
            int y = _pc.GetYear(_currentDisplayDate);
            int m = _pc.GetMonth(_currentDisplayDate);
            string monthName = GetMonthName(m);
            HeaderText.Text = $"{monthName} {PersianDigits.ToFa(y.ToString())}";

            var daysInMonth = _pc.GetDaysInMonth(y, m);
            var firstDayOfMonth = _pc.ToDateTime(y, m, 1, 0, 0, 0, 0);

            int startOffset = ((int)firstDayOfMonth.DayOfWeek + 1) % 7;

            var list = new List<CalendarDayItem>();

            var prevMonthDate = _pc.AddMonths(_currentDisplayDate, -1);
            int prevY = _pc.GetYear(prevMonthDate);
            int prevM = _pc.GetMonth(prevMonthDate);
            int prevDays = _pc.GetDaysInMonth(prevY, prevM);

            for (int i = 0; i < startOffset; i++)
            {
                int dayNum = prevDays - startOffset + i + 1;
                var date = _pc.ToDateTime(prevY, prevM, dayNum, 0, 0, 0, 0);
                list.Add(new CalendarDayItem
                {
                    Date = date,
                    DayText = PersianDigits.ToFa(dayNum.ToString()),
                    IsCurrentMonth = false,
                    IsSelected = false,
                    IsToday = false
                });
            }

            var today = DateTime.Today;
            for (int i = 1; i <= daysInMonth; i++)
            {
                var date = _pc.ToDateTime(y, m, i, 0, 0, 0, 0);
                bool isSelected = SelectedDate.HasValue && SelectedDate.Value.Date == date.Date;
                bool isToday = today.Date == date.Date;

                list.Add(new CalendarDayItem
                {
                    Date = date,
                    DayText = PersianDigits.ToFa(i.ToString()),
                    IsCurrentMonth = true,
                    IsSelected = isSelected,
                    IsToday = isToday
                });
            }

            int remaining = 42 - list.Count;
            var nextMonthDate = _pc.AddMonths(_currentDisplayDate, 1);
            int nextY = _pc.GetYear(nextMonthDate);
            int nextM = _pc.GetMonth(nextMonthDate);
            for (int i = 1; i <= remaining; i++)
            {
                var date = _pc.ToDateTime(nextY, nextM, i, 0, 0, 0, 0);
                list.Add(new CalendarDayItem
                {
                    Date = date,
                    DayText = PersianDigits.ToFa(i.ToString()),
                    IsCurrentMonth = false,
                    IsSelected = false,
                    IsToday = false
                });
            }

            _days = new ObservableCollection<CalendarDayItem>(list);
            DaysItemsControl.ItemsSource = _days;
        }

        private static string GetMonthName(int m) => m switch
        {
            1 => "فروردین",
            2 => "اردیبهشت",
            3 => "خرداد",
            4 => "تیر",
            5 => "مرداد",
            6 => "شهریور",
            7 => "مهر",
            8 => "آبان",
            9 => "آذر",
            10 => "دی",
            11 => "بهمن",
            12 => "اسفند",
            _ => ""
        };

        // ---------- toggle با کلیک روی input ----------

        private void OnInputMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (!IsEnabled) return;
            PART_Popup.IsOpen = !PART_Popup.IsOpen;
            e.Handled = true;
        }

        private void OnPopupOpened(object sender, EventArgs e)
        {
            _currentDisplayDate = SelectedDate ?? DateTime.Today;
            RefreshCalendar();
            InputBorder.SetResourceReference(Border.BorderBrushProperty, "Accent");
        }

        private void OnPopupClosed(object sender, EventArgs e)
        {
            InputBorder.SetResourceReference(Border.BorderBrushProperty, "Border");
        }

        private void OnPrevMonthClick(object sender, RoutedEventArgs e)
        {
            _currentDisplayDate = _pc.AddMonths(_currentDisplayDate, -1);
            _currentDisplayDate = _pc.ToDateTime(_pc.GetYear(_currentDisplayDate), _pc.GetMonth(_currentDisplayDate), 1, 0, 0, 0, 0);
            RefreshCalendar();
            e.Handled = true;
        }

        private void OnNextMonthClick(object sender, RoutedEventArgs e)
        {
            _currentDisplayDate = _pc.AddMonths(_currentDisplayDate, 1);
            _currentDisplayDate = _pc.ToDateTime(_pc.GetYear(_currentDisplayDate), _pc.GetMonth(_currentDisplayDate), 1, 0, 0, 0, 0);
            RefreshCalendar();
            e.Handled = true;
        }

        private void OnDayClick(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is DateTime date)
            {
                SelectedDate = date;
                PART_Popup.IsOpen = false;
            }
            e.Handled = true;
        }
    }

    public class CalendarDayItem
    {
        public DateTime Date { get; set; }
        public string DayText { get; set; } = "";
        public bool IsCurrentMonth { get; set; }
        public bool IsSelected { get; set; }
        public bool IsToday { get; set; }
    }
}