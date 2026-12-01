using StoreIt.Core.Dialogs;
using StoreIt.Services;

namespace StoreIt.Navigation;

public class ShellDialogService : IDialogService
{
    public Task DisplayAlert(string title, string message, string cancel)
        => Shell.Current.DisplayAlertAsync(title, message, cancel);

    public Task<bool> DisplayAlert(string title, string message, string accept, string cancel)
        => Shell.Current.DisplayAlertAsync(title, message, accept, cancel);

    public async Task<T?> DisplaySelectionMenu<T>(string title, string cancel, IReadOnlyList<SelectionOption<T>> options) where T : struct
    {
        var labels = options.Select(o => o.Label).ToArray();
        var selectedLabel = await Shell.Current.DisplayActionSheetAsync(title, cancel, null, labels);

        var index = Array.IndexOf(labels, selectedLabel);
        return index < 0 ? null : options[index].Value;
    }
}