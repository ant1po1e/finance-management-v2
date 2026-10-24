using Microsoft.Win32;

namespace TabunganCeritanya.Services;

public sealed class FileDialogService
{
    public string? PickSavePath(string filter, string defaultFileName)
    {
        var dialog = new SaveFileDialog
        {
            Filter = filter,
            FileName = defaultFileName,
            AddExtension = true,
            OverwritePrompt = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}
