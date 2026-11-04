using System.Windows;
using System.Windows.Controls;
using TabunganCeritanya.Helpers;

namespace TabunganCeritanya.Controls;

public partial class DateField : UserControl
{
    public static readonly DependencyProperty SelectedDateProperty = DependencyProperty.Register(
        nameof(SelectedDate), typeof(DateTime?), typeof(DateField),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTextSourceChanged));

    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.Register(
        nameof(Placeholder), typeof(string), typeof(DateField),
        new PropertyMetadata("Select date", OnTextSourceChanged));

    private DateTime _viewMonth = FirstOfMonth(DateTime.Today);
    private long _closedAt;

    public DateField()
    {
        InitializeComponent();
        UpdateText();
    }

    public DateTime? SelectedDate
    {
        get => (DateTime?)GetValue(SelectedDateProperty);
        set => SetValue(SelectedDateProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    private static void OnTextSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((DateField)d).UpdateText();

    private static DateTime FirstOfMonth(DateTime date) => new(date.Year, date.Month, 1);

    private void UpdateText()
    {
        if (ValueText is null) return;

        if (SelectedDate is { } date)
        {
            ValueText.Text = Formatters.Date(date);
            ValueText.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimaryBrush");
        }
        else
        {
            ValueText.Text = Placeholder;
            ValueText.SetResourceReference(TextBlock.ForegroundProperty, "TextMutedBrush");
        }
    }

    private void OnFieldClick(object sender, RoutedEventArgs e)
    {
        if (Environment.TickCount64 - _closedAt < 250) return;

        _viewMonth = FirstOfMonth(SelectedDate ?? DateTime.Today);
        BuildDays();
        CalendarPopup.IsOpen = true;
    }

    private void OnPopupClosed(object? sender, EventArgs e) => _closedAt = Environment.TickCount64;

    private void OnPreviousMonth(object sender, RoutedEventArgs e)
    {
        _viewMonth = _viewMonth.AddMonths(-1);
        BuildDays();
    }

    private void OnNextMonth(object sender, RoutedEventArgs e)
    {
        _viewMonth = _viewMonth.AddMonths(1);
        BuildDays();
    }

    private void OnToday(object sender, RoutedEventArgs e) => Select(DateTime.Today);

    private void OnDayClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: DateTime date })
            Select(date);
    }

    private void Select(DateTime date)
    {
        SelectedDate = date.Date;
        CalendarPopup.IsOpen = false;
    }

    private void BuildDays()
    {
        MonthText.Text = _viewMonth.ToString("MMMM yyyy", Formatters.En);
        DaysGrid.Children.Clear();

        DateTime first = _viewMonth.AddDays(-(int)_viewMonth.DayOfWeek);

        for (int i = 0; i < 42; i++)
        {
            DateTime date = first.AddDays(i);

            string styleKey =
                SelectedDate?.Date == date ? "DayButtonSelected" :
                date == DateTime.Today ? "DayButtonToday" :
                date.Month != _viewMonth.Month ? "DayButtonOutside" :
                "DayButton";

            var button = new Button
            {
                Content = date.Day.ToString(),
                Tag = date,
                Width = 36,
                Height = 36
            };

            button.SetResourceReference(StyleProperty, styleKey);
            button.Click += OnDayClick;

            DaysGrid.Children.Add(button);
        }
    }
}
