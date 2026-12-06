using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Polyglot;
using StoreIt.Core.BiometricSecurity;
using StoreIt.Core.Brightness;
using StoreIt.Core.Dialogs;
using StoreIt.Core.Models;
using StoreIt.Core.Navigation;
using StoreIt.Core.Persistence;
using StoreIt.Core.Preferences;
using StoreIt.Core.Sharing;
using StoreIt.Sharing.Services;

namespace StoreIt.Maui.ViewModels;

public partial class ViewCardViewModel : ObservableObject
{
    private readonly IDatabaseService _databaseService;
    private readonly IPlatformBrightnessService _brightnessService;
    private readonly IUserPreferencesService _userPreferencesService;
    private readonly IAppNavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IBiometricService _biometricService;
    private readonly ICardShareService _cardShareService;
    private readonly ILocalizedResourcesProvider _resources;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FavoriteActionDescription))]
    [NotifyCanExecuteChangedFor(nameof(EditCardCommand), nameof(DeleteCardCommand),
        nameof(ToggleFavoriteCommand), nameof(ShareCardCommand))]
    private CustomerCard? card;

    private readonly bool isBrightnessControlSupported;
    private bool _brightnessSaved;

    [ObservableProperty]
    private bool showZoomHint;

    [ObservableProperty]
    private bool showCopyHint;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCardCommand), nameof(DeleteCardCommand),
        nameof(ToggleFavoriteCommand), nameof(ShareCardCommand))]
    private bool isAuthenticating = false;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCardCommand), nameof(DeleteCardCommand),
        nameof(ToggleFavoriteCommand), nameof(ShareCardCommand))]
    private bool isLoading = true;

    public bool CanManageCard => Card is not null && !IsLoading && !IsAuthenticating;
    public string FavoriteActionDescription => _resources[Card?.IsFavorite == true
        ? "RemoveFromFavoritesDescription" : "AddToFavoritesDescription"];

    public ViewCardViewModel(IDatabaseService databaseService,
        IPlatformBrightnessService brightnessService,
        IUserPreferencesService userPreferencesService,
        IAppNavigationService appNavigationService,
        IDialogService dialogService,
        IBiometricService biometricService,
        ICardShareService cardShareService, ILocalizedResourcesProvider resources, IMessenger messenger)
    {
        _databaseService = databaseService;
        _brightnessService = brightnessService;
        _userPreferencesService = userPreferencesService;
        _navigationService = appNavigationService;
        _dialogService = dialogService;
        _biometricService = biometricService;
        _cardShareService = cardShareService;
        _resources = resources;
        messenger.Register<ViewCardViewModel, CultureChangedMessage>(this,
            static (recipient, _) => recipient.OnPropertyChanged(nameof(FavoriteActionDescription)));
        isBrightnessControlSupported = _brightnessService.IsBrightnessControlSupported;
    }

    public Task InitializeAsync(int id, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        return LoadCardWithBiometricAsync(id, cancellationToken);
    }

    private async Task LoadCardWithBiometricAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            IsAuthenticating = false;
            IsLoading = true;

            // Load the card first to check whether it is a private card
            var card = await _databaseService.GetCardAsync(id);
            cancellationToken.ThrowIfCancellationRequested();

            if (card == null)
            {
                IsAuthenticating = false;
                await _dialogService.DisplayAlert(_resources["CommonError"], _resources["CardNotFound"], _resources["CommonOK"]);
                cancellationToken.ThrowIfCancellationRequested();
                await _navigationService.GoBack();
                return;
            }

            // Only require authentication for private cards
            if (card.IsPrivate)
            {
                IsAuthenticating = true;

                var isBiometricAvailable = await _biometricService.IsAvailableAsync();
                cancellationToken.ThrowIfCancellationRequested();

                if (isBiometricAvailable)
                {
                    // Require biometric authentication for private cards
                    var authResult = await _biometricService.AuthenticateAsync(_resources["CardViewAuthentication"]);
                    cancellationToken.ThrowIfCancellationRequested();

                    if (!authResult)
                    {
                        // Authentication failed — navigate back
                        await _dialogService.DisplayAlert(_resources["AuthenticationRequiredTitle"],
                            _resources["AuthenticationRequiredMessage"], _resources["CommonOK"]);
                        cancellationToken.ThrowIfCancellationRequested();
                        await _navigationService.GoBack();
                        return;
                    }
                }
                else
                {
                    // Biometrics unavailable but card is private
                    await _dialogService.DisplayAlert(_resources["SecurityUnavailableTitle"],
                        _resources["SecurityUnavailableMessage"], _resources["CommonOK"]);
                    cancellationToken.ThrowIfCancellationRequested();
                    await _navigationService.GoBack();
                    return;
                }
            }

            // Authentication succeeded or not required — load the card
            await SetCardAsync(card, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // The page was left while loading or authenticating.
        }
        catch (Exception ex)
        {
            await _dialogService.DisplayAlert(_resources["CommonError"], string.Format(_resources["AuthenticationFailed"], ex.Message), _resources["CommonOK"]);
            if (!cancellationToken.IsCancellationRequested)
            {
                await _navigationService.GoBack();
            }
        }
        finally
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                IsAuthenticating = false;
                IsLoading = false;
            }
        }
    }

    private async Task SetCardAsync(CustomerCard? card, CancellationToken cancellationToken)
    {
        if (card is not null)
        {
            await _databaseService.UpdateLastUsedAsync(card.Id);
            cancellationToken.ThrowIfCancellationRequested();
            Card = card;

            if (isBrightnessControlSupported)
            {
                // Save original brightness when entering card view
                _brightnessService.SaveOriginalBrightness();
                _brightnessSaved = true;

                if (card.HasBarcode)
                {
                    // For barcode cards: automatically set max brightness and hide slider
                    _brightnessService.SetSystemBrightness(1.0f);
                }
            }

            LoadHints();
        }
        else
        {
            await _dialogService.DisplayAlert(_resources["CommonError"], _resources["CardNotFound"], _resources["CommonOK"]);
            await _navigationService.GoBack();
        }
    }

    private void LoadHints()
    {
        if (_userPreferencesService.GetHintsEnabled())
        {
            ShowZoomHint = Card?.HasBarcode == true;
            ShowCopyHint = Card?.HasCustomCode == true;
        }
        else
        {
            ShowZoomHint = false;
            ShowCopyHint = false;
        }
    }

    [RelayCommand(CanExecute = nameof(CanManageCard))]
    private async Task EditCardAsync()
    {
        try
        {
            await _navigationService.NavigateToEditCardPage(Card?.Id ?? 0);
        }
        catch (Exception ex)
        {
            await _dialogService.DisplayAlert(_resources["CommonError"], string.Format(_resources["CardEditFailed"], ex.Message), _resources["CommonOK"]);
        }
    }

    [RelayCommand(CanExecute = nameof(CanManageCard))]
    private async Task ShareCardAsync()
    {
        var selectedCard = Card;
        if (selectedCard is null)
        {
            return;
        }

        if (selectedCard.IsPrivate && !await _dialogService.DisplayAlert(
                _resources["SharePrivateCardTitle"],
                _resources["SharePrivateCardMessage"],
                _resources["CommonShare"],
                _resources["CommonCancel"]))
        {
            return;
        }

        try
        {
            await _cardShareService.ShareAsync(selectedCard);
        }
        catch (InvalidCardPayloadException ex)
        {
            var key = ex.Reason switch
            {
                InvalidCardPayloadReason.TooMuchData => "SharePayloadTooMuchData",
                InvalidCardPayloadReason.TooLarge => "SharePayloadTooLarge",
                InvalidCardPayloadReason.InvalidCard => "SharePayloadInvalidCard",
                InvalidCardPayloadReason.IncompleteBarcode => "SharePayloadIncompleteBarcode",
                InvalidCardPayloadReason.InvalidBarcode => "SharePayloadInvalidBarcode",
                InvalidCardPayloadReason.InvalidCodeCount => "SharePayloadCodeCount",
                _ => null
            };
            await _dialogService.DisplayAlert(_resources["ShareFailedTitle"],
                key is null ? string.Format(_resources["ShareFailed"], ex.Message) : _resources[key], _resources["CommonOK"]);
        }
        catch (Exception ex)
        {
            await _dialogService.DisplayAlert(_resources["ShareFailedTitle"], string.Format(_resources["ShareFailed"], ex.Message), _resources["CommonOK"]);
        }
    }

    [RelayCommand(CanExecute = nameof(CanManageCard))]
    private async Task DeleteCardAsync()
    {
        var selectedCard = Card;
        if (selectedCard == null)
        {
            return;
        }

        bool confirm = await _dialogService.DisplayAlert(_resources["DeleteCardTitle"],
            string.Format(_resources["DeleteCardMessage"], selectedCard.Name), _resources["CommonYes"], _resources["CommonNo"]);

        if (confirm)
        {
            try
            {
                await _databaseService.DeleteCardAsync(selectedCard);
                await _navigationService.GoBack();
            }
            catch (Exception ex)
            {
                await _dialogService.DisplayAlert(_resources["CommonError"], string.Format(_resources["CardDeleteFailed"], ex.Message), _resources["CommonOK"]);
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanManageCard))]
    private async Task ToggleFavoriteAsync()
    {
        var selectedCard = Card;
        if (selectedCard == null)
        {
            return;
        }

        var wasFavorite = selectedCard.IsFavorite;
        try
        {
            selectedCard.IsFavorite = !wasFavorite;
            await _databaseService.SaveCardAsync(selectedCard);
            OnPropertyChanged(nameof(Card));
            OnPropertyChanged(nameof(FavoriteActionDescription));
        }
        catch (Exception ex)
        {
            selectedCard.IsFavorite = wasFavorite;
            OnPropertyChanged(nameof(Card));
            OnPropertyChanged(nameof(FavoriteActionDescription));
            await _dialogService.DisplayAlert(_resources["CommonError"], string.Format(_resources["FavoriteUpdateFailed"], ex.Message), _resources["CommonOK"]);
        }
    }

    [RelayCommand]
    private Task GoBackAsync() => _navigationService.GoBack();

    public void Deactivate()
    {
        if (_brightnessSaved)
        {
            _brightnessService.RestoreOriginalBrightness();
            _brightnessSaved = false;
        }

        Card = null;
        IsLoading = true;
        IsAuthenticating = false;
        ShowZoomHint = false;
        ShowCopyHint = false;
    }
}
