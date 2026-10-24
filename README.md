# Tabungan Ceritanya (WPF)

WPF version of the WinForms app *Tabungan Ceritanya V2* — .NET 8, MVVM, SQLite.

## Run
Requires Visual Studio 2022 (".NET desktop development" workload) or the .NET 8 SDK on Windows.

    dotnet run

Publish: `dotnet publish -c Release -r win-x64 --self-contained false`

## Database
Uses the same `FinanceLogs` table schema as the old app. Copy your existing `FinanceManagement.db`
next to the .exe (or into `bin/Debug/net8.0-windows/`) and the data is picked up immediately.
The file location is set in `Data/Database.cs`.

## Structure
    Models/       Transaction, FinanceSummary
    Data/         Database (connection + schema), TransactionRepository (all SQL)
    Services/     DialogService (overlay), ToastService, FileDialogService, ExcelExportService
    ViewModels/   Dashboard, Logs, Graph, Main (navigation), dialogs
    Views/        MainWindow + pages + dialogs (XAML)
    Controls/     Icon, LineChart (custom chart), InputAssist (Rp prefix, placeholder, thousands format)
    Resources/    Theme (colors), Icons, Styles, DataTemplates

## Customizing the look
All colors live in `Resources/Theme.xaml`; change `PrimaryBrush` to switch the accent color.
