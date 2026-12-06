using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Polyglot;
using StoreIt.Core.Dialogs;
using StoreIt.Core.Models;
using StoreIt.Core.Navigation;
using StoreIt.Core.Persistence;
using StoreIt.Core.Preferences;
using StoreIt.Core.Sharing;

namespace StoreIt.Maui.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private const string CardSortModePreferenceKey = "CardSortMode";

    private readonly IDatabaseService _databaseService;
    private readonly IAppNavigationService _appNavigationService;
    private readonly IDialogService _dialogService;
    private readonly IUserPreferencesService _userPreferences;
    private readonly IIncomingLinkHandler _incomingLinkHandler;
    private readonly ILocalizedResourcesProvider _resources;

    [ObservableProperty]
    private List<CustomerCard> cards = [];

    [ObservableProperty]
    private string searchText = string.Empty;

    [ObservableProperty]
    private bool isLoading = true;

    private CardSortMode _sortMode;

    public MainViewModel(IDatabaseService databaseService,
        IAppNavigationService appNavigationService, IDialogService dialogService,
        IUserPreferencesService userPreferences, IIncomingLinkHandler incomingLinkHandler,
        ILocalizedResourcesProvider resources)
    {
        _databaseService = databaseService;
        _appNavigationService = appNavigationService;
        _dialogService = dialogService;
        _userPreferences = userPreferences;
        _incomingLinkHandler = incomingLinkHandler;
        _resources = resources;

        var storedMode = _userPreferences.GetString(CardSortModePreferenceKey, nameof(CardSortMode.LastAccessed));
        if (!Enum.TryParse(storedMode, ignoreCase: true, out CardSortMode parsedMode) ||
            !Enum.IsDefined(typeof(CardSortMode), parsedMode))
        {
            parsedMode = CardSortMode.LastAccessed;
        }

        _sortMode = parsedMode;
    }

    [RelayCommand]
    private async Task LoadCardsAsync()
    {
        IsLoading = true;

        try
        {
            Cards = await _databaseService.GetCardsAsync(_sortMode);
        }
        catch (Exception ex)
        {
            await _dialogService.DisplayAlert(_resources["CommonOops"], string.Format(_resources["CardsLoadFailed"], ex.Message), _resources["CommonOK"]);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async void OnCardsImported(object? sender, EventArgs e) => await LoadCardsAsync();

    public void SubscribeToImports()
    {
        _incomingLinkHandler.CardsImported -= OnCardsImported;
        _incomingLinkHandler.CardsImported += OnCardsImported;
    }

    public void UnsubscribeFromImports() => _incomingLinkHandler.CardsImported -= OnCardsImported;

    [RelayCommand]
    private Task AddCardAsync() => _appNavigationService.NavigateToAddCardPage();

    public async Task ActivateAsync()
    {
        try
        {
            if (await _appNavigationService.ResumeCardDetailsAsync())
            {
                await LoadCardsAsync();
            }
        }
        catch (Exception ex)
        {
            await _dialogService.DisplayAlert(_resources["CommonError"], string.Format(_resources["CardViewOpenFailed"], ex.Message), _resources["CommonOK"]);
        }
    }

    [RelayCommand]
    private async Task ViewCardAsync(CustomerCard card)
    {
        if (card is null)
        {
            return;
        }

        try
        {
            await _appNavigationService.NavigateToViewCardPage(card.Id);
            await LoadCardsAsync();
        }
        catch (Exception ex)
        {
            await _dialogService.DisplayAlert(_resources["CommonError"], string.Format(_resources["CardViewOpenFailed"], ex.Message), _resources["CommonOK"]);
        }
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync(CustomerCard card)
    {
        if (card is null)
        {
            return;
        }

        card.IsFavorite = !card.IsFavorite;
        await _databaseService.SaveCardAsync(card);
        await LoadCardsAsync();
    }

    private async Task SortListAsync(CardSortMode selectedMode)
    {
        if (_sortMode == selectedMode)
        {
            return;
        }

        _sortMode = selectedMode;
        _userPreferences.SetString(CardSortModePreferenceKey, selectedMode.ToString());
        await LoadCardsAsync();
    }

    [RelayCommand]
    private async Task OpenSortPickerAsync()
    {
        var selection = await _dialogService.DisplaySelectionMenu<CardSortMode>(
            _resources["SortTitle"],
            _resources["CommonCancel"],
            [
                new(_resources["SortLastAccessed"], CardSortMode.LastAccessed),
                new(_resources["SortNameAscending"], CardSortMode.NameAscending),
                new(_resources["SortNameDescending"], CardSortMode.NameDescending),
            ]);

        if (selection is { } mode)
        {
            await SortListAsync(mode);
        }
    }
}
