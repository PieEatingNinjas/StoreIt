using System.Globalization;
using System.Reflection;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Dispatching;
using Moq;
using Polyglot;
using Polyglot.Maui;
using StoreIt.Core.Localization;
using StoreIt.Core.Misc;
using StoreIt.Core.Navigation;
using StoreIt.Core.Preferences;
using StoreIt.Core.Sharing;
using StoreIt.Core.Theming;
using StoreIt.Core.WhatsNew;
using StoreIt.Maui.Converters;
using StoreIt.Maui.ViewModels;
using StoreIt.Maui.Views;
using StoreIt.Maui.WhatsNew;
using StoreIt.Resources.Strings;
using Xunit;

namespace StoreIt.Maui.Tests;

[Collection("MAUI application")]
public sealed class LocalizationBindingTests
{
    [Fact]
    public void SettingsPage_AppVersion_ShowsNameAndVersion()
    {
        var oldDispatcher = DispatcherProvider.Current;
        var oldApplication = Application.Current;
        var appInfoField = typeof(AppInfo).GetField("currentImplementation", BindingFlags.Static | BindingFlags.NonPublic);
        Assert.NotNull(appInfoField);
        var oldAppInfo = appInfoField.GetValue(null);
        var appInfo = new Mock<IAppInfo>();
        appInfo.SetupGet(info => info.Name).Returns("StoreIt");
        appInfo.SetupGet(info => info.VersionString).Returns("9.8.7");
        var dispatcher = new Mock<IDispatcher>();
        dispatcher.SetupGet(d => d.IsDispatchRequired).Returns(false);
        var dispatcherProvider = new Mock<IDispatcherProvider>();
        dispatcherProvider.Setup(provider => provider.GetForCurrentThread()).Returns(dispatcher.Object);
        SettingsViewModel? viewModel = null;
        try
        {
            DispatcherProvider.SetCurrent(dispatcherProvider.Object);
            appInfoField.SetValue(null, appInfo.Object);
            var resources = new LocalizedResourcesProvider(AppResources.ResourceManager);
            resources.UpdateCulture(CultureInfo.GetCultureInfo("nl"));
            Application.Current = new App(Mock.Of<IWhatsNewService>(), Mock.Of<IIncomingLinkHandler>(), Mock.Of<ILogger<App>>());
            var languages = new Mock<ILanguageService>();
            languages.Setup(service => service.GetCurrentLanguage()).Returns(AppLanguage.Dutch);
            viewModel = new SettingsViewModel(Mock.Of<IThemeService>(), Mock.Of<IUserPreferencesService>(),
                Mock.Of<IAppNavigationService>(), Mock.Of<IWhatsNewService>(), Mock.Of<IUriOpener>(), languages.Object);
            var page = new SettingsPage(viewModel);
            var scroll = Assert.IsType<ScrollView>(page.Content);
            var sections = Assert.IsType<VerticalStackLayout>(scroll.Content);
            var about = Assert.IsType<Border>(sections.Children.Last());
            var aboutContent = Assert.IsType<VerticalStackLayout>(about.Content);
            var versionLabel = Assert.IsType<Label>(aboutContent.Children[1]);

            Assert.Equal("StoreIt v9.8.7", versionLabel.Text);

            resources.UpdateCulture(CultureInfo.GetCultureInfo("en"));
            Assert.Equal("StoreIt v9.8.7", versionLabel.Text);
        }
        finally
        {
            if (viewModel is not null)
            {
                WeakReferenceMessenger.Default.UnregisterAll(viewModel);
            }

            appInfoField.SetValue(null, oldAppInfo);
            Application.Current = oldApplication;
            DispatcherProvider.SetCurrent(oldDispatcher);
        }
    }

    [Fact]
    public void WhatsNewTitle_UsesSelectedLanguageAndCurrentVersion()
    {
        var resources = new LocalizedResourcesProvider(AppResources.ResourceManager);
        var messenger = new WeakReferenceMessenger();
        resources.UpdateCulture(CultureInfo.GetCultureInfo("nl"));
        var viewModel = new WhatsNewViewModel(Mock.Of<IUserPreferencesService>(), Mock.Of<IAppNavigationService>(),
            resources, messenger);
        viewModel.Version = "3.4.5";
        Assert.Equal("Nieuw in versie 3.4.5", viewModel.Title);
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        resources.UpdateCulture(CultureInfo.GetCultureInfo("en"));
        messenger.Send(new CultureChangedMessage(CultureInfo.GetCultureInfo("en")));

        Assert.Equal("New in version 3.4.5", viewModel.Title);
        Assert.Contains(nameof(viewModel.Title), changed);
    }

    [Fact]
    public void ShellAndFormattedBinding_RefreshWhenCultureChanges()
    {
        var oldDispatcher = DispatcherProvider.Current;
        var oldApplication = Application.Current;
        var oldCulture = CultureInfo.CurrentCulture;
        var dispatcher = new Mock<IDispatcher>();
        dispatcher.SetupGet(d => d.IsDispatchRequired).Returns(false);
        var dispatcherProvider = new Mock<IDispatcherProvider>();
        dispatcherProvider.Setup(provider => provider.GetForCurrentThread()).Returns(dispatcher.Object);

        try
        {
            DispatcherProvider.SetCurrent(dispatcherProvider.Object);
            Application.Current = new Application();
            var resources = new LocalizedResourcesProvider(AppResources.ResourceManager);
            var dutch = CultureInfo.GetCultureInfo("nl");
            var english = CultureInfo.GetCultureInfo("en");
            CultureInfo.CurrentCulture = dutch;
            resources.UpdateCulture(dutch);
            var shell = new AppShell();
            var tabs = shell.Items.SelectMany(item => item.Items).SelectMany(section => section.Items).ToArray();
            var date = new DateTime(2026, 1, 2);
            var binding = new MultiBinding { Converter = new LocalizedFormatConverter() };
            binding.Bindings.Add(new TranslateExtension { Key = "LastUsedDate" }.ProvideValue(Mock.Of<IServiceProvider>()));
            binding.Bindings.Add(new Binding { Source = date });
            var label = new Label();
            label.SetBinding(Label.TextProperty, binding);

            Assert.Equal("Mijn Items", tabs[0].Title);
            Assert.Equal("Instellingen", tabs[1].Title);
            Assert.Equal(string.Format(dutch, resources["LastUsedDate"], date), label.Text);

            CultureInfo.CurrentCulture = english;
            resources.UpdateCulture(english);

            Assert.Equal("My Items", tabs[0].Title);
            Assert.Equal("Settings", tabs[1].Title);
            Assert.Equal(string.Format(english, resources["LastUsedDate"], date), label.Text);
        }
        finally
        {
            CultureInfo.CurrentCulture = oldCulture;
            Application.Current = oldApplication;
            DispatcherProvider.SetCurrent(oldDispatcher);
        }
    }
}
