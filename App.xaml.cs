using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Markup;
using TabunganCeritanya.Helpers;
using TabunganCeritanya.ViewModels;
using TabunganCeritanya.Views;

namespace TabunganCeritanya;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        ConfigureCulture();

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(args.Exception.Message, "An error occurred",
                MessageBoxButton.OK, MessageBoxImage.Error);
            args.Handled = true;
        };

        base.OnStartup(e);

        try
        {
            var window = new MainWindow { DataContext = new MainViewModel() };
            MainWindow = window;
            window.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"The application failed to start:\n\n{ex.Message}", "Tabungan Ceritanya",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    private static void ConfigureCulture()
    {
        var culture = Formatters.En;

        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Thread.CurrentThread.CurrentUICulture = culture;

        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));
    }
}
