using System;

namespace StoreIt.Services;

public interface IDialogService
{
    Task DisplayAlert(string title, string message, string cancel);
    Task<bool> DisplayAlert(string title, string message, string accept, string cancel);
    Task<T?> DisplayActionSheet<T>(string title, string cancel, IReadOnlyList<ActionSheetOption<T>> options) where T : struct;
}