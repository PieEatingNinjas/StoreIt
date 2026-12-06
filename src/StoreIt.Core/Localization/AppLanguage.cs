using System.Collections.ObjectModel;

namespace StoreIt.Core.Localization;

public sealed record AppLanguage(string CultureCode, string DisplayName)
{
    public static AppLanguage English { get; } = new("en", "English");
    public static AppLanguage Dutch { get; } = new("nl", "Nederlands");

    public static ReadOnlyCollection<AppLanguage> All { get; } = Array.AsReadOnly<AppLanguage>([Dutch, English]);
}
