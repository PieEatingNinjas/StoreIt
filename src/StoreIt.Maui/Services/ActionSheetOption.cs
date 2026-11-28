namespace StoreIt.Services;

public sealed record ActionSheetOption<T>(string Label, T Value) where T : struct;
