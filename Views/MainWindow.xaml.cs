using System.Windows;
using TabunganCeritanya.Helpers;
using TabunganCeritanya.Services;
using TabunganCeritanya.ViewModels;

namespace TabunganCeritanya.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        if (DataContext is not MainViewModel viewModel) return;

        UpdateTitleBar(viewModel);
        viewModel.Theme.ThemeChanged += (_, _) => UpdateTitleBar(viewModel);
    }

    private void UpdateTitleBar(MainViewModel viewModel) =>
        WindowTheme.SetDarkTitleBar(this, viewModel.Theme.Current == AppTheme.Dark);
}
