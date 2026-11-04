# Tabungan Ceritanya (WPF)

WPF version of the WinForms app *Tabungan Ceritanya V2* — .NET 8, MVVM, SQLite.

## Run
Requires Visual Studio 2022 (".NET desktop development" workload) or the .NET 8 SDK on Windows.

    dotnet run

Publish: `dotnet publish -c Release -r win-x64 --self-contained false`

## Features
- Overview: balance, income/expense totals, quick entry, recent transactions
- Transactions: search, type filter, period chips (4-month terms with year picker, or a custom date range), edit, delete with Undo, Excel export
- Charts: monthly income vs expenses with a year picker
- Settings: light/dark theme, 6-digit PIN lock, backup and restore

## Files stored next to the .exe
    FinanceManagement.db   all transactions (same schema as the old WinForms app)
    settings.json          theme and PIN (stored as a salted PBKDF2 hash, never in plain text)

The PIN is an app-level lock. It does not encrypt the database file.

## Structure
    Models/       Transaction, FinanceSummary
    Data/         Database (connection + schema), TransactionRepository (all SQL)
    Services/     Dialog, Toast (with action), FileDialog, ExcelExport, Settings, Theme, Security, Backup
    ViewModels/   Dashboard, Logs, Graph, Settings, Main (navigation), Lock, PIN dialog, dialogs
    Views/        MainWindow + pages + dialogs (XAML)
    Controls/     Icon, LineChart, InputAssist, PinPad, DateField
    Resources/    Theme (shared), Themes/Light + Dark (palette), Icons, Styles, DataTemplates

## Customizing the look
Shared tokens live in `Resources/Theme.xaml`. Colors per theme live in `Resources/Themes/Light.xaml`
and `Dark.xaml`; both files must define the same keys.
