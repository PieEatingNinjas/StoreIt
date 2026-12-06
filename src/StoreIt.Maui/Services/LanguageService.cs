using System.Globalization;
using Microsoft.Extensions.Logging;
using Polyglot;
using StoreIt.Core.Localization;
using StoreIt.Core.Preferences;

namespace StoreIt.Maui.Services;

public sealed class LanguageService(
    ILocalizationManager localizationManager,
    IUserPreferencesService preferences,
    ILogger<LanguageService> logger) : ILanguageService
{
    private static readonly string[] LegacyPreferenceKeys =
        ["SelectedTheme", "HintsEnabled", "WhatsNewVersion", "CardSortMode"];

    public void Initialize(CultureInfo deviceCulture)
    {
        ArgumentNullException.ThrowIfNull(deviceCulture);

        if (localizationManager.HasUserCulturePreference())
        {
            try
            {
                var savedCulture = localizationManager.GetUserCulture(CultureInfo.GetCultureInfo(AppLanguage.English.CultureCode));
                if (MatchLanguage(savedCulture) is not null)
                {
                    localizationManager.RestorePreviousCulture();
                    return;
                }

                logger.LogWarning("Saved app culture {Culture} is not supported; falling back to English", savedCulture.Name);
            }
            catch (CultureNotFoundException ex)
            {
                logger.LogWarning(ex, "Saved app culture is invalid; falling back to English");
            }

            SetLanguage(AppLanguage.English);
            return;
        }

        // Earlier releases were Dutch-only; keep recognized existing users in Dutch rather than switching them to English.
        var language = LegacyPreferenceKeys.Any(preferences.ContainsKey)
            ? AppLanguage.Dutch
            : MatchLanguage(deviceCulture) ?? AppLanguage.English;
        SetLanguage(language);
    }

    public AppLanguage GetCurrentLanguage()
    {
        var culture = localizationManager.GetUserCulture();
        return MatchLanguage(culture)
            ?? throw new InvalidOperationException($"Unsupported app culture '{culture.Name}'.");
    }

    public void SetLanguage(AppLanguage language)
    {
        ArgumentNullException.ThrowIfNull(language);
        if (!AppLanguage.All.Contains(language))
        {
            throw new ArgumentException("Unsupported app language.", nameof(language));
        }

        localizationManager.UpdateUserCulture(CultureInfo.GetCultureInfo(language.CultureCode));
    }

    private static AppLanguage? MatchLanguage(CultureInfo culture)
    {
        for (var candidate = culture; !candidate.Equals(CultureInfo.InvariantCulture); candidate = candidate.Parent)
        {
            var language = AppLanguage.All.FirstOrDefault(option =>
                option.CultureCode.Equals(candidate.Name, StringComparison.OrdinalIgnoreCase));
            if (language is not null)
            {
                return language;
            }
        }

        return null;
    }
}
