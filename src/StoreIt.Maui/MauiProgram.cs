using System.Globalization;
using CommunityToolkit.Maui;
using DuoExtensions.Maui;
using Microsoft.Extensions.Logging;
using Plugin.Maui.Biometric;
using Plugin.Maui.BottomSheet.Hosting;
using Polyglot.Maui;
using StoreIt.Core.BiometricSecurity;
using StoreIt.Core.Brightness;
using StoreIt.Core.Dialogs;
using StoreIt.Core.Localization;
using StoreIt.Core.Misc;
using StoreIt.Core.Navigation;
using StoreIt.Core.Persistence;
using StoreIt.Core.Preferences;
using StoreIt.Core.Sharing;
using StoreIt.Core.Theming;
using StoreIt.Core.WhatsNew;
using StoreIt.Persistence;
using StoreIt.Maui.Services;
using StoreIt.Maui.ViewModels;
using StoreIt.Maui.Views;
using StoreIt.Maui.WhatsNew;
using StoreIt.Resources.Strings;
using StoreIt.Navigation;
using StoreIt.Services;
using StoreIt.Sharing.Services;
using ZXing.Net.Maui.Controls;
#if MAUI_DEVFLOW
using Microsoft.Maui.DevFlow.Agent;
#endif

namespace StoreIt.Maui;

public static class MauiProgram
{
        public static MauiApp CreateMauiApp()
        {
                var deviceCulture = CultureInfo.CurrentUICulture;
                var builder = MauiApp.CreateBuilder();
                builder
                    .UseMauiApp<App>()
                    .UseMauiCommunityToolkit()
                    .UseBottomSheet()
                    .UseBarcodeReader()
                    .UseEdgeToEdgeCollectionView()
                    .ConfigureFonts(fonts =>
                    {
                            fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                            fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                    })
                    ;

#if MAUI_DEVFLOW
                builder.AddMauiDevFlowAgent();
#endif

                // Services
                builder.Services.AddPolyglot(AppResources.ResourceManager);
                builder.Services.AddSingleton<LanguageService>();
                builder.Services.AddSingleton<ILanguageService>(services => services.GetRequiredService<LanguageService>());
                builder.Services.AddSingleton<IDatabaseService>(_ =>
                    new DatabaseService(Path.Combine(FileSystem.AppDataDirectory, "CustomerCards.db3")));
                builder.Services.AddSingleton<ICardImportStore, DatabaseCardImportStore>();
                builder.Services.AddSingleton<ICardSerializer, CardSerializer>();
                builder.Services.AddSingleton<ICardImportService, CardImportService>();
                builder.Services.AddSingleton<ICardShareService, CardShareService>();
                builder.Services.AddSingleton<IIncomingLinkHandler, IncomingLinkHandler>();
                builder.Services.AddSingleton<IShare>(Share.Default);
                builder.Services.AddSingleton<IUserPreferencesService, UserPreferencesService>();
                builder.Services.AddSingleton<IThemeService, ThemeService>();
                builder.Services.AddSingleton<IPreferences>(Preferences.Default);
                builder.Services.AddSingleton<IAppNavigationService, ShellNavigationService>();
                builder.Services.AddSingleton<IDialogService, ShellDialogService>();
                builder.Services.AddSingleton<IBiometric>(BiometricAuthenticationService.Default);
                builder.Services.AddSingleton<IBiometricService, BiometricService>();
                builder.Services.AddSingleton<IWhatsNewService, WhatsNewService>();
                builder.Services.AddSingleton<IUriOpener, UriOpener>();
                builder.Services.AddSingleton<IUIThreadDispatcher, UIThreadDispatcher>();

                // Platform-specific services
#if ANDROID
                builder.Services.AddSingleton<IPlatformBrightnessService, Platforms.Android.AndroidBrightnessService>();
#elif IOS
                builder.Services.AddSingleton<IPlatformBrightnessService, Platforms.iOS.iOSBrightnessService>();
#elif MACCATALYST
                builder.Services.AddSingleton<IPlatformBrightnessService, Platforms.MacCatalyst.MacCatalystBrightnessService>();
#else
                builder.Services.AddSingleton<IPlatformBrightnessService, Services.FallbackBrightnessService>();
#endif
                // ViewModels
                builder.Services.AddTransient<MainViewModel>();
                builder.Services.AddTransient<AddCardViewModel>();
                builder.Services.AddTransient<ViewCardViewModel>();
                builder.Services.AddTransient<ScanBarcodeViewModel>();
                builder.Services.AddTransient<SettingsViewModel>();
                builder.Services.AddTransient<WhatsNewViewModel>();

                // Pages
                builder.Services.AddTransient<MainPage>();
                builder.Services.AddTransient<AddCardPage>();
                builder.Services.AddBottomSheet<ViewCardPage>(Pages.ViewCardPage);
                builder.Services.AddTransient<ScanBarcodePage>();
                builder.Services.AddTransient<SettingsPage>();

#if DEBUG
                builder.Logging.AddDebug();
#endif

                var app = builder.Build();
                app.Services.GetRequiredService<LanguageService>().Initialize(deviceCulture);
                return app;
        }
}
