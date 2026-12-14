using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Maui.Storage;
using Moq;
using Polyglot;
using StoreIt.Core.Localization;
using StoreIt.Core.Preferences;
using StoreIt.Maui.Services;
using Xunit;

namespace StoreIt.Maui.Tests;

public sealed class LanguageServiceTests
{
    [Theory]
    [InlineData("nl-BE", "nl")]
    [InlineData("nl", "nl")]
    [InlineData("en-US", "en")]
    [InlineData("fr-BE", "fr")]
    [InlineData("fr", "fr")]
    [InlineData("", "en")]
    public void Initialize_NewInstallation_SelectsAndSavesSupportedLanguage(string deviceCulture, string expected)
    {
        var manager = new FakeLocalizationManager();
        var service = CreateService(manager);

        service.Initialize(CultureInfo.GetCultureInfo(deviceCulture));

        Assert.Equal(expected, manager.SavedCulture);
    }

    [Fact]
    public void SupportedLanguages_CanBeSelectedAndMatchedAtStartup()
    {
        foreach (var language in AppLanguage.All)
        {
            var manager = new FakeLocalizationManager();
            var service = CreateService(manager);

            service.Initialize(CultureInfo.GetCultureInfo(language.CultureCode));
            Assert.Equal(language, service.GetCurrentLanguage());
            Assert.Equal(language.CultureCode, manager.SavedCulture);

            service.SetLanguage(language);
            Assert.Equal(language.CultureCode, manager.SavedCulture);
        }
    }

    [Theory]
    [InlineData("SelectedTheme")]
    [InlineData("HintsEnabled")]
    [InlineData("WhatsNewVersion")]
    [InlineData("CardSortMode")]
    public void Initialize_LegacyPreferencePresent_SelectsDutch(string key)
    {
        var preferences = new Mock<IUserPreferencesService>();
        preferences.Setup(p => p.ContainsKey(key)).Returns(true);
        var manager = new FakeLocalizationManager();
        var service = CreateService(manager, preferences.Object);

        service.Initialize(CultureInfo.GetCultureInfo("en-US"));

        Assert.Equal("nl", manager.SavedCulture);
        preferences.Verify(p => p.ContainsKey(key), Times.Once);
    }

    [Fact]
    public void Initialize_LegacyFalsePreference_SelectsDutchWithoutReadingItsValue()
    {
        var storage = new Mock<IPreferences>();
        storage.Setup(p => p.ContainsKey("HintsEnabled", null)).Returns(true);
        storage.Setup(p => p.Get("HintsEnabled", It.IsAny<bool>(), null)).Returns(false);
        var manager = new FakeLocalizationManager();
        var service = CreateService(manager, new UserPreferencesService(storage.Object));

        service.Initialize(CultureInfo.GetCultureInfo("en"));

        Assert.Equal("nl", manager.SavedCulture);
        storage.Verify(p => p.Get("HintsEnabled", It.IsAny<bool>(), null), Times.Never);
    }

    [Fact]
    public void Initialize_UnrelatedPreference_DoesNotTriggerMigration()
    {
        var preferences = new Mock<IUserPreferencesService>();
        preferences.Setup(p => p.ContainsKey("NewPreference")).Returns(true);
        var manager = new FakeLocalizationManager();
        var service = CreateService(manager, preferences.Object);

        service.Initialize(CultureInfo.GetCultureInfo("en"));

        Assert.Equal("en", manager.SavedCulture);
        preferences.Verify(p => p.ContainsKey("NewPreference"), Times.Never);
    }

    [Theory]
    [InlineData("en")]
    [InlineData("nl")]
    [InlineData("fr-FR")]
    [InlineData("nl-BE")]
    public void Initialize_SavedLanguage_TakesPrecedenceAndIsRestored(string savedCulture)
    {
        var preferences = new Mock<IUserPreferencesService>();
        preferences.Setup(p => p.ContainsKey(It.IsAny<string>())).Returns(true);
        var manager = new FakeLocalizationManager { SavedCulture = savedCulture };
        var service = CreateService(manager, preferences.Object);

        service.Initialize(CultureInfo.GetCultureInfo("fr"));

        Assert.Equal(savedCulture, manager.SavedCulture);
        var expectedLanguage = savedCulture.StartsWith("nl", StringComparison.Ordinal) ? AppLanguage.Dutch
            : savedCulture.StartsWith("fr", StringComparison.Ordinal) ? AppLanguage.French
            : AppLanguage.English;
        Assert.Equal(expectedLanguage, service.GetCurrentLanguage());
        Assert.Equal(1, manager.RestoreCount);
        Assert.Equal(0, manager.UpdateCount);
        preferences.Verify(p => p.ContainsKey(It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("de")]
    [InlineData("not_a_valid_culture!")]
    [InlineData("")]
    public void Initialize_InvalidOrUnsupportedSavedLanguage_FallsBackToEnglish(string savedCulture)
    {
        var manager = new FakeLocalizationManager { SavedCulture = savedCulture };
        var service = CreateService(manager);

        service.Initialize(CultureInfo.GetCultureInfo("nl-BE"));

        Assert.Equal(AppLanguage.English, service.GetCurrentLanguage());
        if (savedCulture.Length > 0)
        {
            Assert.Equal("en", manager.SavedCulture);
        }
    }

    [Fact]
    public void Initialize_AndLanguageChange_SurviveRestartsAndDeviceLocaleChanges()
    {
        var manager = new FakeLocalizationManager();
        var service = CreateService(manager);
        service.Initialize(CultureInfo.GetCultureInfo("nl-BE"));
        service.SetLanguage(AppLanguage.English);

        var restartedManager = new FakeLocalizationManager { SavedCulture = manager.SavedCulture };
        var restartedService = CreateService(restartedManager);
        restartedService.Initialize(CultureInfo.GetCultureInfo("nl-NL"));
        restartedService.Initialize(CultureInfo.GetCultureInfo("fr"));

        Assert.Equal(AppLanguage.English, restartedService.GetCurrentLanguage());
        Assert.Equal("en", restartedManager.SavedCulture);
        Assert.Equal(0, restartedManager.UpdateCount);
    }

    [Fact]
    public void SetLanguage_UnsupportedValue_ThrowsWithoutSaving()
    {
        var manager = new FakeLocalizationManager();
        var service = CreateService(manager);

        Assert.Throws<ArgumentException>(() => service.SetLanguage(new AppLanguage("de", "Deutsch")));
        Assert.Null(manager.SavedCulture);
    }

    private static LanguageService CreateService(FakeLocalizationManager manager, IUserPreferencesService? preferences = null)
        => new(manager, preferences ?? Mock.Of<IUserPreferencesService>(), NullLogger<LanguageService>.Instance);

    private sealed class FakeLocalizationManager : ILocalizationManager
    {
        private CultureInfo? _currentCulture;
        public string? SavedCulture { get; set; }
        public int RestoreCount { get; private set; }
        public int UpdateCount { get; private set; }

        public bool HasUserCulturePreference() => SavedCulture is not null;

        public CultureInfo GetUserCulture(CultureInfo? defaultCulture = null)
            => _currentCulture ??= string.IsNullOrEmpty(SavedCulture)
                ? defaultCulture ?? CultureInfo.CurrentCulture
                : CultureInfo.GetCultureInfo(SavedCulture);

        public void RestorePreviousCulture(CultureInfo? defaultCulture = null)
        {
            _currentCulture = GetUserCulture(defaultCulture);
            RestoreCount++;
        }

        public void UpdateUserCulture(CultureInfo cultureInfo)
        {
            SavedCulture = cultureInfo.Name;
            _currentCulture = cultureInfo;
            UpdateCount++;
        }
    }
}
