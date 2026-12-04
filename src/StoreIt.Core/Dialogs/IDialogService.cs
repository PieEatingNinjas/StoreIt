
namespace StoreIt.Core.Dialogs;

public interface IDialogService
{
    Task DisplayAlert(string title, string message, string cancel);
    Task<bool> DisplayAlert(string title, string message, string accept, string cancel);
    Task<T?> DisplaySelectionMenu<T>(string title, string cancel, IReadOnlyList<SelectionOption<T>> options) where T : struct;
    
}