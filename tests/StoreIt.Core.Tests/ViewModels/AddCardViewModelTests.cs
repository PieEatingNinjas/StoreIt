using System.Globalization;
using CommunityToolkit.Mvvm.Messaging;
using Moq;
using Polyglot;
using StoreIt.Core.BiometricSecurity;
using StoreIt.Core.Dialogs;
using StoreIt.Core.Helpers;
using StoreIt.Core.Models;
using StoreIt.Core.Navigation;
using StoreIt.Core.Persistence;
using StoreIt.Core.Preferences;
using StoreIt.Core.Tests.Support;
using StoreIt.Maui.ViewModels;
using ZXing;

namespace StoreIt.Core.Tests.ViewModels;

[Collection("Barcode messaging")]
public sealed class AddCardViewModelTests : IDisposable
{
    private readonly Mock<IDatabaseService> _database = new();
    private readonly Mock<IUserPreferencesService> _preferences = new();
    private readonly Mock<IAppNavigationService> _navigation = new();
    private readonly Mock<IDialogService> _dialogs = new();
    private readonly Mock<IBiometricService> _biometrics = new();
    private readonly WeakReferenceMessenger _messenger = new();
    private readonly LocalizedResourcesProvider _resources = TestResources.Create();
    private AddCardViewModel? _viewModel;

    public AddCardViewModelTests()
    {
        _preferences.Setup(service => service.GetHintsEnabled()).Returns(true);
        _biometrics.Setup(service => service.IsAvailableAsync()).ReturnsAsync(true);
        _biometrics.Setup(service => service.AuthenticateAsync(It.IsAny<string>())).ReturnsAsync(true);
    }

    private AddCardViewModel CreateViewModel()
    {
        _viewModel = new(_database.Object, _preferences.Object, _navigation.Object, _dialogs.Object, _biometrics.Object,
            _resources, _messenger);
        return _viewModel;
    }

    public void Dispose()
    {
        if (_viewModel is not null)
        {
            WeakReferenceMessenger.Default.UnregisterAll(_viewModel);
        }
    }

    [Fact]
    public void CultureChange_RefreshesDynamicLabelsWithoutChangingCardState()
    {
        var viewModel = CreateViewModel();
        viewModel.Name = "Customer";
        viewModel.CodeInput = "123";
        var selectedColor = viewModel.SelectedColorObject;
        var selectedType = viewModel.SelectedCodeType;
        var colorValue = viewModel.SelectedColor;
        var codeFormat = viewModel.SelectedDisplayAs;
        var textOption = viewModel.CodeTypeOptions.First(option => option.Format == CodeTypeCatalog.TextFormat);
        var changes = new List<string?>();
        textOption.PropertyChanged += (_, args) => changes.Add(args.PropertyName);
        Assert.Equal("Alleen tekst", textOption.Title);

        _resources.UpdateCulture(CultureInfo.GetCultureInfo("en"));
        _messenger.Send(new CultureChangedMessage(CultureInfo.GetCultureInfo("en")));

        Assert.Equal("New Item", viewModel.Title);
        Assert.Equal("Text only", textOption.Title);
        Assert.Equal("No barcode. Ideal for access codes or PINs", textOption.Subtitle);
        Assert.Contains(nameof(textOption.Title), changes);
        Assert.Contains(nameof(textOption.Subtitle), changes);
        Assert.Contains(nameof(textOption.StatusText), changes);
        Assert.Equal("Orange", viewModel.AvailableColors[0].Name);
        Assert.Equal("Customer", viewModel.Name);
        Assert.Equal("123", viewModel.CodeInput);
        Assert.Equal(colorValue, viewModel.SelectedColor);
        Assert.Equal(codeFormat, viewModel.SelectedDisplayAs);
        Assert.Same(selectedColor, viewModel.SelectedColorObject);
        Assert.Same(selectedType, viewModel.SelectedCodeType);
    }

    [Fact]
    public async Task SaveCard_NewTextCard_TrimsInputAndPersistsBeforeNavigatingBack()
    {
        var data = new CardFaker().Generate();
        CustomerCard? savedCard = null;
        _database.Setup(service => service.SaveCardAsync(It.IsAny<CustomerCard>()))
            .Callback<CustomerCard>(card => savedCard = card).ReturnsAsync(1);
        var viewModel = CreateViewModel();
        viewModel.Name = $"  {data.Name}  ";
        viewModel.Description = $"  {data.Description}  ";
        viewModel.CodeInput = $"  {data.CustomCode}  ";
        viewModel.SelectColorCommand.Execute(viewModel.AvailableColors[1]);

        await viewModel.SaveCardCommand.ExecuteAsync(null);

        var saved = Assert.IsType<CustomerCard>(savedCard);
        _database.Verify(service => service.SaveCardAsync(saved), Times.Once);
        Assert.Equal(0, saved.Id);
        Assert.Equal(data.Name, saved.Name);
        Assert.Equal(data.Description, saved.Description);
        Assert.Equal(data.CustomCode, saved.CustomCode);
        Assert.Null(saved.BarcodeData);
        Assert.Null(saved.BarcodeFormat);
        Assert.Equal(viewModel.AvailableColors[1].Value, saved.Color);
        _dialogs.Verify(service => service.DisplayAlert("Succes", "Item opgeslagen!", "OK"), Times.Once);
        _navigation.Verify(service => service.GoBack(), Times.Once);
    }

    [Fact]
    public async Task SaveCard_NewBarcodeCard_PersistsBarcodeInsteadOfText()
    {
        CustomerCard? savedCard = null;
        _database.Setup(service => service.SaveCardAsync(It.IsAny<CustomerCard>()))
            .Callback<CustomerCard>(card => savedCard = card).ReturnsAsync(1);
        var viewModel = CreateViewModel();
        viewModel.Name = new CardFaker().Generate().Name;
        viewModel.CodeInput = " 5901234123457 ";
        viewModel.SelectedDisplayAs = nameof(BarcodeFormat.EAN_13);
        await viewModel.SetIsPrivateCardCommand(true);

        await viewModel.SaveCardCommand.ExecuteAsync(null);

        var saved = Assert.IsType<CustomerCard>(savedCard);
        _database.Verify(service => service.SaveCardAsync(saved), Times.Once);
        Assert.Equal("5901234123457", saved.BarcodeData);
        Assert.Equal(BarcodeFormat.EAN_13, saved.BarcodeFormat);
        Assert.Null(saved.CustomCode);
        Assert.True(saved.IsPrivate);
    }

    [Fact]
    public async Task SaveCard_EditingExistingCard_PreservesIdentityFavoriteAndPrivacy()
    {
        var original = new CardFaker().Generate();
        original.IsFavorite = true;
        original.IsPrivate = true;
        _database.Setup(service => service.GetCardAsync(original.Id)).ReturnsAsync(original);
        CustomerCard? savedCard = null;
        _database.Setup(service => service.SaveCardAsync(It.IsAny<CustomerCard>()))
            .Callback<CustomerCard>(card => savedCard = card).ReturnsAsync(1);
        var viewModel = CreateViewModel();
        viewModel.Init(original.Id);
        Assert.True(viewModel.IsEditing);
        Assert.Equal(original.Name, viewModel.Name);
        Assert.Equal(original.CustomCode, viewModel.CodeInput);
        Assert.Equal(original.Color, viewModel.SelectedColor);
        viewModel.Name = "Updated name";

        await viewModel.SaveCardCommand.ExecuteAsync(null);

        var saved = Assert.IsType<CustomerCard>(savedCard);
        _database.Verify(service => service.SaveCardAsync(saved), Times.Once);
        Assert.Equal(original.Id, saved.Id);
        Assert.Equal("Updated name", saved.Name);
        Assert.True(saved.IsFavorite);
        Assert.True(saved.IsPrivate);
        Assert.Equal(original.CustomCode, saved.CustomCode);
        _dialogs.Verify(service => service.DisplayAlert("Succes", "Item bijgewerkt!", "OK"), Times.Once);
    }

    [Theory]
    [InlineData("", "1234", "naam")]
    [InlineData("   ", "1234", "naam")]
    [InlineData("Membership", "", "code")]
    [InlineData("Membership", "   ", "code")]
    public async Task SaveCard_RequiredInputMissing_ShowsValidationWithoutSaving(
        string name, string code, string expectedMessage)
    {
        var viewModel = CreateViewModel();
        viewModel.Name = name;
        viewModel.CodeInput = code;

        await viewModel.SaveCardCommand.ExecuteAsync(null);

        _dialogs.Verify(service => service.DisplayAlert("Validatie",
            It.Is<string>(message => message.Contains(expectedMessage)), "OK"), Times.Once);
        _database.Verify(service => service.SaveCardAsync(It.IsAny<CustomerCard>()), Times.Never);
        _navigation.Verify(service => service.GoBack(), Times.Never);
    }

    [Fact]
    public async Task SaveCard_InvalidScannedBarcode_RejectsWithoutLosingSelectedFormat()
    {
        var viewModel = CreateViewModel();
        viewModel.Name = "Membership";
        viewModel.OnBarcodeReceived(new BarcodeResult { Data = "123", Format = BarcodeFormat.EAN_13 });

        await viewModel.SaveCardCommand.ExecuteAsync(null);

        Assert.Equal(nameof(BarcodeFormat.EAN_13), viewModel.SelectedDisplayAs);
        Assert.False(Assert.IsType<CodeTypeOption>(viewModel.SelectedCodeType).IsValid);
        _dialogs.Verify(service => service.DisplayAlert("Validatie",
            It.Is<string>(message => message.Contains("niet geldig")), "OK"), Times.Once);
        _database.Verify(service => service.SaveCardAsync(It.IsAny<CustomerCard>()), Times.Never);
        _navigation.Verify(service => service.GoBack(), Times.Never);
    }

    [Fact]
    public async Task SaveCard_DatabaseFails_ShowsErrorAndDoesNotNavigate()
    {
        _database.Setup(service => service.SaveCardAsync(It.IsAny<CustomerCard>()))
            .ThrowsAsync(new InvalidOperationException("Storage full"));
        var viewModel = CreateViewModel();
        viewModel.Name = "Membership";
        viewModel.CodeInput = "12345";

        await viewModel.SaveCardCommand.ExecuteAsync(null);

        _dialogs.Verify(service => service.DisplayAlert("Fout",
            It.Is<string>(message => message.Contains("Storage full")), "OK"), Times.Once);
        _navigation.Verify(service => service.GoBack(), Times.Never);
    }

    [Fact]
    public void Init_DatabaseFails_ShowsLoadError()
    {
        _database.Setup(service => service.GetCardAsync(42))
            .ThrowsAsync(new InvalidOperationException("Cannot load"));
        var viewModel = CreateViewModel();

        viewModel.Init(42);

        _dialogs.Verify(service => service.DisplayAlert("Ooops...",
            It.Is<string>(message => message.Contains("Cannot load")), "OK"), Times.Once);
        _database.Verify(service => service.SaveCardAsync(It.IsAny<CustomerCard>()), Times.Never);
    }

    [Fact]
    public void Init_ExistingBarcodeCard_LoadsBarcodeAndFormat()
    {
        var card = new CardFaker().Generate();
        card.BarcodeData = "5901234123457";
        card.BarcodeFormat = BarcodeFormat.EAN_13;
        card.CustomCode = null;
        _database.Setup(service => service.GetCardAsync(card.Id)).ReturnsAsync(card);
        var viewModel = CreateViewModel();

        viewModel.Init(card.Id);

        Assert.Equal(card.BarcodeData, viewModel.CodeInput);
        Assert.Equal(nameof(BarcodeFormat.EAN_13), viewModel.SelectedDisplayAs);
        Assert.True(viewModel.IsEditing);
    }

    [Fact]
    public void CodeInput_TypedValueInvalidatesBarcodeSelection_FallsBackToText()
    {
        var viewModel = CreateViewModel();
        viewModel.CodeInput = "5901234123457";
        viewModel.SelectedDisplayAs = nameof(BarcodeFormat.EAN_13);

        viewModel.CodeInput = "ABC";

        Assert.Equal(CodeTypeCatalog.TextFormat, viewModel.SelectedDisplayAs);
        Assert.DoesNotContain(viewModel.CodeTypeOptions, option => option.Format == nameof(BarcodeFormat.EAN_13));
        Assert.All(viewModel.CodeTypeOptions, option => Assert.Equal("ABC", option.PreviewValue));
        Assert.Single(viewModel.CodeTypeOptions, option => option.IsSelected);
    }

    [Fact]
    public void CodeInput_Cleared_RestoresSamplePreviewsAndBarcodeOptions()
    {
        var viewModel = CreateViewModel();
        viewModel.CodeInput = "ABC";

        viewModel.CodeInput = "";

        Assert.Contains(viewModel.CodeTypeOptions, option => option.Format == nameof(BarcodeFormat.EAN_13));
        Assert.All(viewModel.CodeTypeOptions, option =>
        {
            Assert.True(option.IsSample);
            Assert.Equal(option.SampleValue, option.PreviewValue);
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OpenScanBarcodePage_ReceivedResult_UpdatesCodeAndHintAndUnregisters(bool hintsEnabled)
    {
        _preferences.Setup(service => service.GetHintsEnabled()).Returns(hintsEnabled);
        var viewModel = CreateViewModel();
        await viewModel.OpenScanBarcodePageCommand.ExecuteAsync(null);
        await viewModel.OpenScanBarcodePageCommand.ExecuteAsync(null);

        WeakReferenceMessenger.Default.Send(new BarcodeResult { Data = "Member-123", Format = BarcodeFormat.QR_CODE });
        WeakReferenceMessenger.Default.Send(new BarcodeResult { Data = "Ignored", Format = BarcodeFormat.CODE_128 });

        Assert.Equal("Member-123", viewModel.CodeInput);
        Assert.Equal(nameof(BarcodeFormat.QR_CODE), viewModel.SelectedDisplayAs);
        Assert.Equal(hintsEnabled, viewModel.ShowSaveHint);
        _navigation.Verify(service => service.NavigateToScanBarCodePage(), Times.Exactly(2));
        Assert.False(WeakReferenceMessenger.Default.IsRegistered<BarcodeResult>(viewModel));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public async Task SetIsPrivate_NewCard_OnlyEnablesPrivacyAfterSuccessfulAuthentication(
        bool available, bool authenticated, bool expectedPrivate)
    {
        _biometrics.Setup(service => service.IsAvailableAsync()).ReturnsAsync(available);
        _biometrics.Setup(service => service.AuthenticateAsync(It.IsAny<string>())).ReturnsAsync(authenticated);
        var viewModel = CreateViewModel();

        await viewModel.SetIsPrivateCardCommand(true);

        Assert.Equal(expectedPrivate, viewModel.IsPrivate);
        Assert.Equal(available, viewModel.IsPrivateOptionAvailable);
        _biometrics.Verify(service => service.AuthenticateAsync(It.IsAny<string>()), Times.Exactly(available ? 1 : 0));
    }

    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public async Task SetIsPrivate_ExistingPrivateCard_OnlyRemovesPrivacyAfterSuccessfulAuthentication(
        bool available, bool authenticated, bool expectedPrivate)
    {
        var card = new CardFaker().Generate();
        card.IsPrivate = true;
        _database.Setup(service => service.GetCardAsync(card.Id)).ReturnsAsync(card);
        _biometrics.Setup(service => service.IsAvailableAsync()).ReturnsAsync(available);
        _biometrics.Setup(service => service.AuthenticateAsync(It.IsAny<string>())).ReturnsAsync(authenticated);
        var viewModel = CreateViewModel();
        viewModel.Init(card.Id);

        await viewModel.SetIsPrivateCardCommand(false);

        Assert.Equal(expectedPrivate, viewModel.IsPrivate);
        _biometrics.Verify(service => service.AuthenticateAsync(It.IsAny<string>()), Times.Exactly(available ? 1 : 0));
    }

    [Fact]
    public async Task SetIsPrivate_AuthenticationAlreadyPending_DoesNotStartSecondPrompt()
    {
        var authenticated = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _biometrics.Setup(service => service.AuthenticateAsync(It.IsAny<string>())).Returns(authenticated.Task);
        var viewModel = CreateViewModel();

        var firstChange = viewModel.SetIsPrivateCardCommand(true);
        await viewModel.SetIsPrivateCardCommand(true);

        _biometrics.Verify(service => service.AuthenticateAsync(It.IsAny<string>()), Times.Once);
        Assert.False(viewModel.IsPrivate);
        authenticated.SetResult(true);
        await firstChange;
        Assert.True(viewModel.IsPrivate);
    }

    [Fact]
    public async Task Cancel_NavigatesBackWithoutSaving()
    {
        var viewModel = CreateViewModel();

        await viewModel.CancelCommand.ExecuteAsync(null);

        _navigation.Verify(service => service.GoBack(), Times.Once);
        _database.Verify(service => service.SaveCardAsync(It.IsAny<CustomerCard>()), Times.Never);
    }
}
