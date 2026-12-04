namespace StoreIt.Core.Dialogs;

public sealed record SelectionOption<T>(string Label, T Value) where T : struct;
