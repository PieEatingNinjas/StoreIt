using Moq;
using StoreIt.Core.Dialogs;
using StoreIt.Core.Models;
using StoreIt.Core.Navigation;
using StoreIt.Core.Persistence;
using StoreIt.Core.Preferences;
using StoreIt.Core.Sharing;
using StoreIt.Core.Tests.Support;
using StoreIt.Maui.ViewModels;

namespace StoreIt.Core.Tests.ViewModels;

public sealed class MainViewModelTests
{
    private readonly Mock<IDatabaseService> _database = new();
    private readonly Mock<IAppNavigationService> _navigation = new();
    private readonly Mock<IDialogService> _dialogs = new();
    private readonly Mock<IUserPreferencesService> _preferences = new();
    private readonly Mock<IIncomingLinkHandler> _incomingLinks = new();

    public MainViewModelTests()
    {
        _preferences.Setup(service => service.GetString("CardSortMode", "LastAccessed")).Returns("LastAccessed");
        _database.Setup(service => service.GetCardsAsync(It.IsAny<CardSortMode>())).ReturnsAsync([]);
    }

    private MainViewModel CreateViewModel() =>
        new(_database.Object, _navigation.Object, _dialogs.Object, _preferences.Object, _incomingLinks.Object, TestResources.Create());

    [Theory]
    [InlineData("NameAscending", CardSortMode.NameAscending)]
    [InlineData("namedescending", CardSortMode.NameDescending)]
    [InlineData("LastAccessed", CardSortMode.LastAccessed)]
    [InlineData("not-a-mode", CardSortMode.LastAccessed)]
    [InlineData("99", CardSortMode.LastAccessed)]
    public async Task LoadCards_StoredSortMode_UsesValidModeOrDefault(string stored, CardSortMode expected)
    {
        _preferences.Setup(service => service.GetString("CardSortMode", "LastAccessed")).Returns(stored);
        var cards = new CardFaker().Generate(3);
        _database.Setup(service => service.GetCardsAsync(expected)).ReturnsAsync(cards);
        var viewModel = CreateViewModel();

        await viewModel.LoadCardsCommand.ExecuteAsync(null);

        _database.Verify(service => service.GetCardsAsync(expected), Times.Once);
        Assert.Equal(cards, viewModel.Cards);
        Assert.False(viewModel.IsLoading);
    }

    [Fact]
    public async Task LoadCards_NoCards_DisplaysEmptyList()
    {
        var viewModel = CreateViewModel();
        viewModel.Cards = new CardFaker().Generate(2);

        await viewModel.LoadCardsCommand.ExecuteAsync(null);

        Assert.Empty(viewModel.Cards);
        Assert.False(viewModel.IsLoading);
    }

    [Fact]
    public async Task LoadCards_DatabaseFails_ShowsErrorAndStopsLoading()
    {
        _database.Setup(service => service.GetCardsAsync(It.IsAny<CardSortMode>()))
            .ThrowsAsync(new InvalidOperationException("Database unavailable"));
        var viewModel = CreateViewModel();
        var previousCards = new CardFaker().Generate(2);
        viewModel.Cards = previousCards;

        await viewModel.LoadCardsCommand.ExecuteAsync(null);

        Assert.Same(previousCards, viewModel.Cards);
        _dialogs.Verify(service => service.DisplayAlert("Ooops...",
            It.Is<string>(message => message.Contains("Database unavailable")), "OK"), Times.Once);
        Assert.False(viewModel.IsLoading);
    }

    [Fact]
    public async Task AddCard_NavigatesToAddPage()
    {
        var viewModel = CreateViewModel();

        await viewModel.AddCardCommand.ExecuteAsync(null);

        _navigation.Verify(service => service.NavigateToAddCardPage(), Times.Once);
    }

    [Fact]
    public async Task ViewCard_DetailsDismissed_ReloadsCardsAfterNavigationCompletes()
    {
        var card = new CardFaker().Generate();
        var dismissed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _navigation.Setup(service => service.NavigateToViewCardPage(card.Id)).Returns(dismissed.Task);
        var viewModel = CreateViewModel();

        var viewing = viewModel.ViewCardCommand.ExecuteAsync(card);

        _navigation.Verify(service => service.NavigateToViewCardPage(card.Id), Times.Once);
        _database.Verify(service => service.GetCardsAsync(It.IsAny<CardSortMode>()), Times.Never);
        dismissed.SetResult();
        await viewing;
        _database.Verify(service => service.GetCardsAsync(It.IsAny<CardSortMode>()), Times.Once);
    }

    [Fact]
    public async Task ViewCard_NavigationFails_ShowsErrorWithoutReloading()
    {
        _navigation.Setup(service => service.NavigateToViewCardPage(It.IsAny<int>()))
            .ThrowsAsync(new InvalidOperationException("Cannot navigate"));
        var viewModel = CreateViewModel();

        await viewModel.ViewCardCommand.ExecuteAsync(new CardFaker().Generate());

        _dialogs.Verify(service => service.DisplayAlert("Fout",
            It.Is<string>(message => message.Contains("Cannot navigate")), "OK"), Times.Once);
        _database.Verify(service => service.GetCardsAsync(It.IsAny<CardSortMode>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Activate_ResumedDetails_ReloadsOnlyWhenResumed(bool resumed)
    {
        _navigation.Setup(service => service.ResumeCardDetailsAsync()).ReturnsAsync(resumed);
        var viewModel = CreateViewModel();

        await viewModel.ActivateAsync();

        _database.Verify(service => service.GetCardsAsync(It.IsAny<CardSortMode>()), Times.Exactly(resumed ? 1 : 0));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ToggleFavorite_SavesOppositeValueAndReloads(bool wasFavorite)
    {
        var card = new CardFaker().Generate();
        card.IsFavorite = wasFavorite;
        var viewModel = CreateViewModel();

        await viewModel.ToggleFavoriteCommand.ExecuteAsync(card);

        Assert.Equal(!wasFavorite, card.IsFavorite);
        _database.Verify(service => service.SaveCardAsync(card), Times.Once);
        _database.Verify(service => service.GetCardsAsync(It.IsAny<CardSortMode>()), Times.Once);
    }

    [Theory]
    [InlineData("Naam (A-Z)", CardSortMode.NameAscending)]
    [InlineData("Naam (Z-A)", CardSortMode.NameDescending)]
    public async Task OpenSortPicker_NewSelection_PersistsModeAndReloads(string label, CardSortMode expected)
    {
        _dialogs.Setup(service => service.DisplaySelectionMenu("Sorteren op", "Annuleren",
            It.Is<IReadOnlyList<SelectionOption<CardSortMode>>>(options =>
                options.Any(option => option.Label == label && option.Value == expected)))).ReturnsAsync(expected);
        var viewModel = CreateViewModel();

        await viewModel.OpenSortPickerCommand.ExecuteAsync(null);

        _preferences.Verify(service => service.SetString("CardSortMode", expected.ToString()), Times.Once);
        _database.Verify(service => service.GetCardsAsync(expected), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(CardSortMode.LastAccessed)]
    public async Task OpenSortPicker_CancelledOrUnchanged_DoesNotSaveOrReload(CardSortMode? selection)
    {
        _dialogs.Setup(service => service.DisplaySelectionMenu("Sorteren op", "Annuleren",
            It.IsAny<IReadOnlyList<SelectionOption<CardSortMode>>>())).ReturnsAsync(selection);
        var viewModel = CreateViewModel();

        await viewModel.OpenSortPickerCommand.ExecuteAsync(null);

        _preferences.Verify(service => service.SetString(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _database.Verify(service => service.GetCardsAsync(It.IsAny<CardSortMode>()), Times.Never);
    }

    [Fact]
    public async Task OpenSortPicker_EnglishLabels_PreservesStableSortMode()
    {
        _dialogs.Setup(service => service.DisplaySelectionMenu("Sort by", "Cancel",
            It.Is<IReadOnlyList<SelectionOption<CardSortMode>>>(options =>
                options.Any(option => option.Label == "Name (A-Z)" && option.Value == CardSortMode.NameAscending))))
            .ReturnsAsync(CardSortMode.NameAscending);
        var viewModel = new MainViewModel(_database.Object, _navigation.Object, _dialogs.Object, _preferences.Object,
            _incomingLinks.Object, TestResources.Create("en"));

        await viewModel.OpenSortPickerCommand.ExecuteAsync(null);

        _preferences.Verify(service => service.SetString("CardSortMode", nameof(CardSortMode.NameAscending)), Times.Once);
    }
}
