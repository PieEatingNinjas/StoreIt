using CommunityToolkit.Mvvm.Messaging;
using Moq;
using StoreIt.Core.Localization;
using StoreIt.Core.Misc;
using StoreIt.Core.Navigation;
using StoreIt.Core.Preferences;
using StoreIt.Core.Theming;
using StoreIt.Core.WhatsNew;
using StoreIt.Maui.ViewModels;

namespace StoreIt.Core.Tests.ViewModels;

public sealed class SettingsViewModelTests : IDisposable
{
    private readonly Mock<IThemeService> _themes = new();
    private readonly Mock<IUserPreferencesService> _preferences = new();
    private readonly Mock<IAppNavigationService> _navigation = new();
    private readonly Mock<IWhatsNewService> _whatsNew = new();
    private readonly Mock<IUriOpener> _uriOpener = new();
    private readonly Mock<ILanguageService> _languages = new();
    private SettingsViewModel? _viewModel;

    public SettingsViewModelTests() => _languages.SetReturnsDefault(AppLanguage.English);

    private SettingsViewModel CreateViewModel()
    {
        _viewModel = new(_themes.Object, _preferences.Object, _navigation.Object, _whatsNew.Object, _uriOpener.Object, _languages.Object);
        return _viewModel;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LanguageSelection_LoadsAndChangesLanguage(bool startInEnglish)
    {
        var initialLanguage = startInEnglish ? AppLanguage.English : AppLanguage.Dutch;
        _languages.Setup(service => service.GetCurrentLanguage()).Returns(initialLanguage);
        var viewModel = CreateViewModel();
        Assert.Equal(initialLanguage, viewModel.SelectedLanguage);
        Assert.Equal(AppLanguage.All, viewModel.AvailableLanguages);
        _languages.Verify(service => service.SetLanguage(It.IsAny<AppLanguage>()), Times.Never);

        var selectedLanguage = initialLanguage == AppLanguage.English ? AppLanguage.Dutch : AppLanguage.English;
        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);
        viewModel.SelectedLanguage = selectedLanguage;

        Assert.Equal(selectedLanguage, viewModel.SelectedLanguage);
        Assert.Contains(nameof(viewModel.SelectedLanguage), changedProperties);
        _languages.Verify(service => service.SetLanguage(selectedLanguage), Times.Once);
    }

    [Fact]
    public void LanguageSelection_NullOrSameSelection_DoesNotChangeOrSaveLanguage()
    {
        var viewModel = CreateViewModel();

        viewModel.SelectedLanguage = null;
        viewModel.SelectedLanguage = AppLanguage.English;

        Assert.Equal(AppLanguage.English, viewModel.SelectedLanguage);
        _languages.Verify(service => service.SetLanguage(It.IsAny<AppLanguage>()), Times.Never);
    }

    [Fact]
    public void LanguageSelection_WhenSavingFails_LeavesSelectionUnchanged()
    {
        var viewModel = CreateViewModel();
        _languages.Setup(service => service.SetLanguage(AppLanguage.Dutch)).Throws<InvalidOperationException>();

        Assert.Throws<InvalidOperationException>(() => viewModel.SelectedLanguage = AppLanguage.Dutch);
        Assert.Equal(AppLanguage.English, viewModel.SelectedLanguage);
    }

    public void Dispose()
    {
        if (_viewModel is not null)
        {
            WeakReferenceMessenger.Default.UnregisterAll(_viewModel);
        }
    }

    [Theory]
    [InlineData(ThemeOption.System, true)]
    [InlineData(ThemeOption.Light, false)]
    [InlineData(ThemeOption.Dark, true)]
    public void Constructor_LoadsExistingThemeAndHints(ThemeOption theme, bool hintsEnabled)
    {
        _themes.Setup(service => service.GetCurrentTheme()).Returns(theme);
        _preferences.Setup(service => service.GetHintsEnabled()).Returns(hintsEnabled);

        var viewModel = CreateViewModel();

        Assert.Equal(theme, viewModel.SelectedTheme);
        Assert.Equal(hintsEnabled, viewModel.HintsEnabled);
        Assert.Equal(theme == ThemeOption.System, viewModel.IsSystemTheme);
        Assert.Equal(theme == ThemeOption.Light, viewModel.IsLightTheme);
        Assert.Equal(theme == ThemeOption.Dark, viewModel.IsDarkTheme);
        _themes.Verify(service => service.SetTheme(It.IsAny<ThemeOption>()), Times.Never);
    }

    [Theory]
    [InlineData(ThemeOption.System)]
    [InlineData(ThemeOption.Light)]
    [InlineData(ThemeOption.Dark)]
    public void ThemeSelected_AppliesAndSelectsTheme(ThemeOption theme)
    {
        var viewModel = CreateViewModel();

        viewModel.ThemeSelectedCommand.Execute(theme);

        Assert.Equal(theme, viewModel.SelectedTheme);
        _themes.Verify(service => service.SetTheme(theme), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void HintsEnabled_Changed_PersistsPreference(bool enabled)
    {
        _preferences.Setup(service => service.GetHintsEnabled()).Returns(!enabled);
        var viewModel = CreateViewModel();
        _preferences.Invocations.Clear();

        viewModel.HintsEnabled = enabled;

        _preferences.Verify(service => service.SetHintsEnabled(enabled), Times.Once);
    }

    [Fact]
    public void ThemeChangedMessage_NotifiesThemeBindings()
    {
        var viewModel = CreateViewModel();
        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        WeakReferenceMessenger.Default.Send(new ThemeChangedMessage(ThemeOption.Dark));

        Assert.Contains(nameof(viewModel.IsSystemTheme), changedProperties);
        Assert.Contains(nameof(viewModel.IsLightTheme), changedProperties);
        Assert.Contains(nameof(viewModel.IsDarkTheme), changedProperties);
        Assert.Contains(nameof(viewModel.SelectedTheme), changedProperties);
    }

    [Fact]
    public async Task OpenWhatsNew_BypassesPreviouslyViewedCheck()
    {
        var viewModel = CreateViewModel();

        await viewModel.OpenWhatsNewCommand.ExecuteAsync(null);

        _whatsNew.Verify(service => service.ShowLatestWhatsNewAsync(true), Times.Once);
    }

    [Fact]
    public async Task OpenRepository_OpensStoreItWebsite()
    {
        var viewModel = CreateViewModel();

        await viewModel.OpenRepositoryCommand.ExecuteAsync(null);

        _uriOpener.Verify(service => service.OpenAsync(new Uri("https://store-it.bull-it.be")), Times.Once);
    }

    [Fact]
    public async Task GoBack_NavigatesBack()
    {
        var viewModel = CreateViewModel();

        await viewModel.GoBackCommand.ExecuteAsync(null);

        _navigation.Verify(service => service.GoBack(), Times.Once);
    }
}
