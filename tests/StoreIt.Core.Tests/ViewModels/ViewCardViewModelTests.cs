using System.Globalization;
using CommunityToolkit.Mvvm.Messaging;
using Moq;
using Polyglot;
using StoreIt.Core.BiometricSecurity;
using StoreIt.Core.Brightness;
using StoreIt.Core.Dialogs;
using StoreIt.Core.Models;
using StoreIt.Core.Navigation;
using StoreIt.Core.Persistence;
using StoreIt.Core.Preferences;
using StoreIt.Core.Sharing;
using StoreIt.Core.Tests.Support;
using StoreIt.Maui.ViewModels;
using StoreIt.Sharing.Services;
using ZXing;

namespace StoreIt.Core.Tests.ViewModels;

public sealed class ViewCardViewModelTests
{
    private readonly Mock<IDatabaseService> _database = new();
    private readonly Mock<IPlatformBrightnessService> _brightness = new();
    private readonly Mock<IUserPreferencesService> _preferences = new();
    private readonly Mock<IAppNavigationService> _navigation = new();
    private readonly Mock<IDialogService> _dialogs = new();
    private readonly Mock<IBiometricService> _biometrics = new();
    private readonly Mock<ICardShareService> _sharing = new();
    private readonly CustomerCard _card = new CardFaker().Generate();

    public ViewCardViewModelTests()
    {
        _database.Setup(service => service.GetCardAsync(It.IsAny<int>())).ReturnsAsync(_card);
        _brightness.SetupGet(service => service.IsBrightnessControlSupported).Returns(true);
        _preferences.Setup(service => service.GetHintsEnabled()).Returns(true);
        _biometrics.Setup(service => service.IsAvailableAsync()).ReturnsAsync(true);
        _biometrics.Setup(service => service.AuthenticateAsync(It.IsAny<string>())).ReturnsAsync(true);
    }

    private ViewCardViewModel CreateViewModel() =>
        new(_database.Object, _brightness.Object, _preferences.Object, _navigation.Object, _dialogs.Object, _biometrics.Object,
            _sharing.Object, TestResources.Create(), new WeakReferenceMessenger());

    [Fact]
    public async Task CultureChange_FavoriteDescriptionUpdatesForCurrentCard()
    {
        var resources = TestResources.Create();
        var messenger = new WeakReferenceMessenger();
        var viewModel = new ViewCardViewModel(_database.Object, _brightness.Object, _preferences.Object, _navigation.Object,
            _dialogs.Object, _biometrics.Object, _sharing.Object, resources, messenger);
        _card.IsFavorite = true;
        await viewModel.InitializeAsync(_card.Id);
        Assert.Equal("Verwijderen uit favorieten", viewModel.FavoriteActionDescription);
        var changed = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        resources.UpdateCulture(CultureInfo.GetCultureInfo("en"));
        messenger.Send(new CultureChangedMessage(CultureInfo.GetCultureInfo("en")));

        Assert.Equal("Remove from favorites", viewModel.FavoriteActionDescription);
        Assert.Contains(nameof(viewModel.FavoriteActionDescription), changed);
    }

    [Fact]
    public async Task ShareCard_KnownPayloadFailure_UsesLocalizedMessage()
    {
        _card.IsPrivate = false;
        _sharing.Setup(service => service.ShareAsync(_card, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidCardPayloadException("technical message", reason: InvalidCardPayloadReason.InvalidBarcode));
        var viewModel = new ViewCardViewModel(_database.Object, _brightness.Object, _preferences.Object, _navigation.Object,
            _dialogs.Object, _biometrics.Object, _sharing.Object, TestResources.Create("en"), new WeakReferenceMessenger());
        await viewModel.InitializeAsync(_card.Id);

        await viewModel.ShareCardCommand.ExecuteAsync(null);

        _dialogs.Verify(service => service.DisplayAlert("Sharing failed", "The card's barcode is invalid.", "OK"), Times.Once);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ShareCard_PrivateCardRequiresConfirmation(bool isPrivate, bool confirmed)
    {
        _card.IsPrivate = isPrivate;
        _dialogs.Setup(service => service.DisplayAlert(
            It.IsAny<string>(), It.IsAny<string>(), "Delen", "Annuleren")).ReturnsAsync(confirmed);
        var viewModel = CreateViewModel();
        await viewModel.InitializeAsync(_card.Id);

        await viewModel.ShareCardCommand.ExecuteAsync(null);

        _sharing.Verify(service => service.ShareAsync(_card, It.IsAny<CancellationToken>()),
            isPrivate && !confirmed ? Times.Never : Times.Once);
    }

    [Fact]
    public async Task Initialize_PublicCard_LoadsWithoutAuthenticationAndUpdatesLastUsed()
    {
        var viewModel = CreateViewModel();

        await viewModel.InitializeAsync(_card.Id);

        Assert.Same(_card, viewModel.Card);
        _database.Verify(service => service.UpdateLastUsedAsync(_card.Id), Times.Once);
        _biometrics.Verify(service => service.IsAvailableAsync(), Times.Never);
        _biometrics.Verify(service => service.AuthenticateAsync(It.IsAny<string>()), Times.Never);
        Assert.True(viewModel.CanManageCard);
        Assert.False(viewModel.IsLoading);
        _dialogs.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Initialize_PrivateCard_AuthenticatesBeforeExposingCard()
    {
        var card = new CardFaker().Generate();
        card.IsPrivate = true;
        _database.Setup(service => service.GetCardAsync(card.Id)).ReturnsAsync(card);
        var authentication = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _biometrics.Setup(service => service.AuthenticateAsync(It.IsAny<string>())).Returns(authentication.Task);
        var viewModel = CreateViewModel();

        var loading = viewModel.InitializeAsync(card.Id);

        Assert.True(viewModel.IsAuthenticating);
        Assert.Null(viewModel.Card);
        _database.Verify(service => service.UpdateLastUsedAsync(It.IsAny<int>()), Times.Never);
        Assert.False(viewModel.EditCardCommand.CanExecute(null));
        Assert.False(viewModel.DeleteCardCommand.CanExecute(null));
        Assert.False(viewModel.ToggleFavoriteCommand.CanExecute(null));

        authentication.SetResult(true);
        await loading;

        Assert.Same(card, viewModel.Card);
        _biometrics.Verify(service => service.AuthenticateAsync(It.IsAny<string>()), Times.Once);
        _database.Verify(service => service.UpdateLastUsedAsync(card.Id), Times.Once);
        Assert.False(viewModel.IsAuthenticating);
        Assert.True(viewModel.EditCardCommand.CanExecute(null));
        Assert.True(viewModel.DeleteCardCommand.CanExecute(null));
        Assert.True(viewModel.ToggleFavoriteCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(false, true, "Beveiliging niet beschikbaar")]
    [InlineData(true, false, "Authenticatie vereist")]
    public async Task Initialize_PrivateCardWithoutAccess_DoesNotExposeCardAndNavigatesBack(
        bool available, bool authenticated, string alertTitle)
    {
        var card = new CardFaker().Generate();
        card.IsPrivate = true;
        _database.Setup(service => service.GetCardAsync(card.Id)).ReturnsAsync(card);
        _biometrics.Setup(service => service.IsAvailableAsync()).ReturnsAsync(available);
        _biometrics.Setup(service => service.AuthenticateAsync(It.IsAny<string>())).ReturnsAsync(authenticated);
        var viewModel = CreateViewModel();

        await viewModel.InitializeAsync(card.Id);

        Assert.Null(viewModel.Card);
        _database.Verify(service => service.UpdateLastUsedAsync(It.IsAny<int>()), Times.Never);
        _brightness.Verify(service => service.SaveOriginalBrightness(), Times.Never);
        _dialogs.Verify(service => service.DisplayAlert(alertTitle, It.IsAny<string>(), "OK"), Times.Once);
        _navigation.Verify(service => service.GoBack(), Times.Once);
        _biometrics.Verify(service => service.AuthenticateAsync(It.IsAny<string>()), Times.Exactly(available ? 1 : 0));
        Assert.False(viewModel.CanManageCard);
        Assert.False(viewModel.IsLoading);
        Assert.False(viewModel.IsAuthenticating);
    }

    [Fact]
    public async Task Initialize_MissingCard_ShowsErrorAndNavigatesBack()
    {
        _database.Setup(service => service.GetCardAsync(42)).ReturnsAsync((CustomerCard?)null);
        var viewModel = CreateViewModel();

        await viewModel.InitializeAsync(42);

        Assert.Null(viewModel.Card);
        _dialogs.Verify(service => service.DisplayAlert("Fout", "Item niet gevonden.", "OK"), Times.Once);
        _navigation.Verify(service => service.GoBack(), Times.Once);
        _database.Verify(service => service.UpdateLastUsedAsync(It.IsAny<int>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Initialize_DependencyThrows_ShowsErrorAndNavigatesBack(bool authenticationFails)
    {
        var error = new InvalidOperationException("Service unavailable");
        if (authenticationFails)
        {
            var card = new CardFaker().Generate();
            card.IsPrivate = true;
            _database.Setup(service => service.GetCardAsync(It.IsAny<int>())).ReturnsAsync(card);
            _biometrics.Setup(service => service.AuthenticateAsync(It.IsAny<string>())).ThrowsAsync(error);
        }
        else
        {
            _database.Setup(service => service.GetCardAsync(It.IsAny<int>())).ThrowsAsync(error);
        }
        var viewModel = CreateViewModel();

        await viewModel.InitializeAsync(42);

        Assert.Null(viewModel.Card);
        _dialogs.Verify(service => service.DisplayAlert("Fout",
            It.Is<string>(message => message.Contains(error.Message)), "OK"), Times.Once);
        _navigation.Verify(service => service.GoBack(), Times.Once);
        Assert.False(viewModel.IsAuthenticating);
        Assert.False(viewModel.IsLoading);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Initialize_CancelledWhileAwaitingDependency_DoesNotExposeCardOrNavigate(bool duringAuthentication)
    {
        var card = new CardFaker().Generate();
        card.IsPrivate = duringAuthentication;
        _database.Setup(service => service.GetCardAsync(card.Id)).ReturnsAsync(card);
        var loaded = new TaskCompletionSource<CustomerCard?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var authenticated = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (duringAuthentication)
        {
            _biometrics.Setup(service => service.AuthenticateAsync(It.IsAny<string>())).Returns(authenticated.Task);
        }
        else
        {
            _database.Setup(service => service.GetCardAsync(card.Id)).Returns(loaded.Task);
        }

        using var cancellation = new CancellationTokenSource();
        var viewModel = CreateViewModel();

        var loading = viewModel.InitializeAsync(card.Id, cancellation.Token);
        cancellation.Cancel();
        viewModel.Deactivate();
        loaded.SetResult(card);
        authenticated.SetResult(true);
        await loading;

        Assert.Null(viewModel.Card);
        _database.Verify(service => service.UpdateLastUsedAsync(It.IsAny<int>()), Times.Never);
        _dialogs.VerifyNoOtherCalls();
        _navigation.Verify(service => service.GoBack(), Times.Never);
        _brightness.Verify(service => service.SaveOriginalBrightness(), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Initialize_InvalidId_ThrowsWithoutDatabaseAccess(int id)
    {
        var viewModel = CreateViewModel();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => viewModel.InitializeAsync(id));

        _database.Verify(service => service.GetCardAsync(It.IsAny<int>()), Times.Never);
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public async Task Initialize_CodeAndDeviceCapabilities_ControlBrightnessAndHints(
        bool barcode, bool brightnessSupported, bool hintsEnabled)
    {
        var card = new CardFaker().Generate();
        card.BarcodeData = barcode ? "5901234123457" : null;
        card.BarcodeFormat = barcode ? BarcodeFormat.EAN_13 : null;
        card.CustomCode = barcode ? null : "MEM-12345";
        _database.Setup(service => service.GetCardAsync(card.Id)).ReturnsAsync(card);
        _brightness.SetupGet(service => service.IsBrightnessControlSupported).Returns(brightnessSupported);
        _preferences.Setup(service => service.GetHintsEnabled()).Returns(hintsEnabled);
        var viewModel = CreateViewModel();

        await viewModel.InitializeAsync(card.Id);

        _brightness.Verify(service => service.SaveOriginalBrightness(), Times.Exactly(brightnessSupported ? 1 : 0));
        _brightness.Verify(service => service.SetSystemBrightness(1.0f),
            Times.Exactly(barcode && brightnessSupported ? 1 : 0));
        _brightness.Verify(service => service.SetSystemBrightness(It.IsAny<float>()),
            Times.Exactly(barcode && brightnessSupported ? 1 : 0));
        Assert.Equal(barcode && hintsEnabled, viewModel.ShowZoomHint);
        Assert.Equal(!barcode && hintsEnabled, viewModel.ShowCopyHint);
    }

    [Fact]
    public async Task Deactivate_LoadedCard_RestoresBrightnessOnceAndClearsSensitiveState()
    {
        var viewModel = CreateViewModel();
        await viewModel.InitializeAsync(42);

        viewModel.Deactivate();
        viewModel.Deactivate();

        _brightness.Verify(service => service.RestoreOriginalBrightness(), Times.Once);
        Assert.Null(viewModel.Card);
        Assert.True(viewModel.IsLoading);
        Assert.False(viewModel.IsAuthenticating);
        Assert.False(viewModel.ShowCopyHint);
        Assert.False(viewModel.ShowZoomHint);
        Assert.False(viewModel.CanManageCard);
    }

    [Fact]
    public void Deactivate_WithoutLoading_DoesNotRestoreUnsavedBrightness()
    {
        var viewModel = CreateViewModel();

        viewModel.Deactivate();

        _brightness.Verify(service => service.RestoreOriginalBrightness(), Times.Never);
    }

    [Fact]
    public async Task EditCard_LoadedCard_NavigatesToEditPage()
    {
        var viewModel = CreateViewModel();
        await viewModel.InitializeAsync(42);

        await viewModel.EditCardCommand.ExecuteAsync(null);

        var card = Assert.IsType<CustomerCard>(viewModel.Card);
        _navigation.Verify(service => service.NavigateToEditCardPage(card.Id), Times.Once);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DeleteCard_Confirmation_DeletesAndNavigatesOnlyWhenConfirmed(bool confirmed)
    {
        _dialogs.Setup(service => service.DisplayAlert("Ben je zeker?", It.IsAny<string>(), "Ja", "Nee"))
            .ReturnsAsync(confirmed);
        var viewModel = CreateViewModel();
        await viewModel.InitializeAsync(42);

        await viewModel.DeleteCardCommand.ExecuteAsync(null);

        var card = Assert.IsType<CustomerCard>(viewModel.Card);
        _dialogs.Verify(service => service.DisplayAlert("Ben je zeker?",
            It.Is<string>(message => message.Contains(card.Name)), "Ja", "Nee"), Times.Once);
        _database.Verify(service => service.DeleteCardAsync(card), Times.Exactly(confirmed ? 1 : 0));
        _navigation.Verify(service => service.GoBack(), Times.Exactly(confirmed ? 1 : 0));
    }

    [Fact]
    public async Task DeleteCard_DatabaseFails_ShowsErrorAndStaysOnPage()
    {
        _dialogs.Setup(service => service.DisplayAlert("Ben je zeker?", It.IsAny<string>(), "Ja", "Nee"))
            .ReturnsAsync(true);
        _database.Setup(service => service.DeleteCardAsync(It.IsAny<CustomerCard>()))
            .ThrowsAsync(new InvalidOperationException("Delete failed"));
        var viewModel = CreateViewModel();
        await viewModel.InitializeAsync(42);

        await viewModel.DeleteCardCommand.ExecuteAsync(null);

        _dialogs.Verify(service => service.DisplayAlert("Fout",
            It.Is<string>(message => message.Contains("Delete failed")), "OK"), Times.Once);
        _navigation.Verify(service => service.GoBack(), Times.Never);
        Assert.NotNull(viewModel.Card);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ToggleFavorite_SaveSucceeds_PersistsChangeAndNotifiesBinding(bool wasFavorite)
    {
        var card = new CardFaker().Generate();
        card.IsFavorite = wasFavorite;
        _database.Setup(service => service.GetCardAsync(card.Id)).ReturnsAsync(card);
        var viewModel = CreateViewModel();
        await viewModel.InitializeAsync(card.Id);
        var notifications = new List<string?>();
        viewModel.PropertyChanged += (_, args) => notifications.Add(args.PropertyName);

        await viewModel.ToggleFavoriteCommand.ExecuteAsync(null);

        Assert.Equal(!wasFavorite, card.IsFavorite);
        _database.Verify(service => service.SaveCardAsync(card), Times.Once);
        Assert.Contains(nameof(viewModel.Card), notifications);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ToggleFavorite_SaveFails_RestoresPreviousValueAndShowsError(bool wasFavorite)
    {
        var card = new CardFaker().Generate();
        card.IsFavorite = wasFavorite;
        _database.Setup(service => service.GetCardAsync(card.Id)).ReturnsAsync(card);
        _database.Setup(service => service.SaveCardAsync(card)).ThrowsAsync(new InvalidOperationException("Save failed"));
        var viewModel = CreateViewModel();
        await viewModel.InitializeAsync(card.Id);

        await viewModel.ToggleFavoriteCommand.ExecuteAsync(null);

        Assert.Equal(wasFavorite, card.IsFavorite);
        _dialogs.Verify(service => service.DisplayAlert("Fout",
            It.Is<string>(message => message.Contains("Save failed")), "OK"), Times.Once);
    }
}
