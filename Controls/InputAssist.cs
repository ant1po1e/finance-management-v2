using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace TabunganCeritanya.Controls;

public static class InputAssist
{
    private const int MaxDigits = 15;

    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.RegisterAttached("Placeholder", typeof(string), typeof(InputAssist),
            new PropertyMetadata(string.Empty));

    public static string GetPlaceholder(DependencyObject d) => (string)d.GetValue(PlaceholderProperty);
    public static void SetPlaceholder(DependencyObject d, string value) => d.SetValue(PlaceholderProperty, value);

    public static readonly DependencyProperty PrefixProperty =
        DependencyProperty.RegisterAttached("Prefix", typeof(string), typeof(InputAssist),
            new PropertyMetadata(string.Empty));

    public static string GetPrefix(DependencyObject d) => (string)d.GetValue(PrefixProperty);
    public static void SetPrefix(DependencyObject d, string value) => d.SetValue(PrefixProperty, value);

    public static readonly DependencyProperty ThousandsProperty =
        DependencyProperty.RegisterAttached("Thousands", typeof(bool), typeof(InputAssist),
            new PropertyMetadata(false, OnThousandsChanged));

    public static bool GetThousands(DependencyObject d) => (bool)d.GetValue(ThousandsProperty);
    public static void SetThousands(DependencyObject d, bool value) => d.SetValue(ThousandsProperty, value);

    private static void OnThousandsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBox textBox) return;

        textBox.PreviewTextInput -= OnPreviewTextInput;
        textBox.TextChanged -= OnTextChanged;
        DataObject.RemovePastingHandler(textBox, OnPaste);

        if (e.NewValue is true)
        {
            textBox.PreviewTextInput += OnPreviewTextInput;
            textBox.TextChanged += OnTextChanged;
            DataObject.AddPastingHandler(textBox, OnPaste);
        }
    }

    private static void OnPreviewTextInput(object sender, TextCompositionEventArgs e) =>
        e.Handled = !e.Text.All(char.IsDigit);

    private static void OnPaste(object sender, DataObjectPastingEventArgs e)
    {
        if (e.DataObject.GetData(DataFormats.UnicodeText) is not string text ||
            !text.All(c => char.IsDigit(c) || c == '.' || c == ' '))
        {
            e.CancelCommand();
        }
    }

    private static void OnTextChanged(object sender, TextChangedEventArgs e)
    {
        var textBox = (TextBox)sender;
        string current = textBox.Text;

        string digits = new(current.Where(char.IsDigit).ToArray());
        if (digits.Length > MaxDigits) digits = digits[..MaxDigits];

        string formatted = digits.Length == 0
            ? ""
            : long.Parse(digits).ToString("N0", Helpers.Formatters.Id);

        if (formatted == current) return;

        int digitsBeforeCaret = current.Take(textBox.CaretIndex).Count(char.IsDigit);

        textBox.Text = formatted;

        int caret = 0;
        int counted = 0;
        while (caret < formatted.Length && counted < digitsBeforeCaret)
        {
            if (char.IsDigit(formatted[caret])) counted++;
            caret++;
        }

        textBox.CaretIndex = caret;
    }
}
