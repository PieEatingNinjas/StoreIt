using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Polyglot;
using StoreIt.Core.Navigation;
using StoreIt.Core.Preferences;

namespace StoreIt.Maui.WhatsNew;

public partial class WhatsNewViewModel : ObservableObject
{
    private readonly IUserPreferencesService _prefs;
    private readonly IAppNavigationService _navigationService;
    private readonly ILocalizedResourcesProvider _resources;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Title))]
    private string version;

    public string Title => string.Format(_resources["WhatsNewVersionTitle"], Version);

    [ObservableProperty] private bool isHideForFutureVisible;

    public WhatsNewViewModel(IUserPreferencesService prefs, IAppNavigationService navigationService,
        ILocalizedResourcesProvider resources, IMessenger messenger)
    {
        _prefs = prefs;
        _navigationService = navigationService;
        _resources = resources;
        messenger.Register<WhatsNewViewModel, CultureChangedMessage>(this,
            static (recipient, _) => recipient.OnPropertyChanged(nameof(Title)));

        var latest = WhatsNewRegistry.Items.OrderByDescending(i => i.Id).First();
        Version = latest.Version ?? AppInfo.VersionString;
        isHideForFutureVisible = (_prefs.GetLastViewedWhatsNewId() ?? int.MinValue) < latest.Id;
    }

    [RelayCommand]
    private void Close()
    {
        _navigationService.GoBack();
    }

    [RelayCommand]
    private void HideForFuture()
    {
        _prefs.SetLastViewedWhatsNewId(WhatsNewRegistry.Items.OrderByDescending(i => i.Id).First().Id);
        Close();
    }
}
