using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Maui.Controls;
using Moq;
using StoreIt.Core.Localization;
using StoreIt.Core.Misc;
using StoreIt.Core.Navigation;
using StoreIt.Core.Preferences;
using StoreIt.Core.Theming;
using StoreIt.Core.WhatsNew;
using StoreIt.Maui.ViewModels;
using Xunit;

namespace StoreIt.Maui.Tests;

public sealed class LanguagePickerBindingTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LanguagePicker_DisplaysStoredChoiceAndSavesNewSelection(bool startInEnglish)
    {
        var initialLanguage = startInEnglish ? AppLanguage.English : AppLanguage.Dutch;
        var newLanguage = startInEnglish ? AppLanguage.Dutch : AppLanguage.English;
        var languages = new Mock<ILanguageService>();
        languages.Setup(service => service.GetCurrentLanguage()).Returns(initialLanguage);
        var viewModel = new SettingsViewModel(
            Mock.Of<IThemeService>(),
            Mock.Of<IUserPreferencesService>(),
            Mock.Of<IAppNavigationService>(),
            Mock.Of<IWhatsNewService>(),
            Mock.Of<IUriOpener>(),
            languages.Object);

        try
        {
            var picker = new Picker();
            picker.SetBinding(Picker.ItemsSourceProperty, static (SettingsViewModel vm) => vm.AvailableLanguages);
            picker.ItemDisplayBinding = Binding.Create(static (AppLanguage language) => language.DisplayName);
            picker.SetBinding(Picker.SelectedItemProperty, static (SettingsViewModel vm) => vm.SelectedLanguage,
                mode: BindingMode.TwoWay);
            picker.BindingContext = viewModel;

            Assert.Equal(initialLanguage, picker.SelectedItem);
            Assert.Equal(AppLanguage.All.Select(language => language.DisplayName), picker.Items);
            languages.Verify(service => service.SetLanguage(It.IsAny<AppLanguage>()), Times.Never);

            picker.SelectedItem = newLanguage;

            Assert.Equal(newLanguage, viewModel.SelectedLanguage);
            languages.Verify(service => service.SetLanguage(newLanguage), Times.Once);

        }
        finally
        {
            WeakReferenceMessenger.Default.UnregisterAll(viewModel);
        }
    }
}
