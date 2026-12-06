using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Polyglot;
using StoreIt.Core.BiometricSecurity;
using StoreIt.Core.Dialogs;
using StoreIt.Core.Helpers;
using StoreIt.Core.Models;
using StoreIt.Core.Navigation;
using StoreIt.Core.Persistence;
using StoreIt.Core.Preferences;
using ZXing;

namespace StoreIt.Maui.ViewModels;

public partial class AddCardViewModel : ObservableObject
{
    private const string TextDisplayOption = CodeTypeCatalog.TextFormat;
    private static readonly (string Key, string Value)[] ColorDefinitions =
    [
        ("ColorOrange", "#FF6B35"), ("ColorBlue", "#2196F3"),
        ("ColorGreen", "#4CAF50"), ("ColorRed", "#F44336"),
        ("ColorPurple", "#9C27B0"), ("ColorTeal", "#009688"),
        ("ColorIndigo", "#3F51B5"), ("ColorPink", "#E91E63")
    ];

    private readonly IDatabaseService _databaseService;
    private readonly IUserPreferencesService _userPreferencesService;
    private readonly IAppNavigationService _navigationService;
    private readonly IDialogService _dialogService;
    private readonly IBiometricService _biometricService;
    private readonly ILocalizedResourcesProvider _resources;

    private CustomerCard? _originalCard;
    private bool _cannotChangeIsPrivate;
    private bool _isUpdatingCodeTypeOptions;
    private bool _keepSelectedCodeType;

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private string codeInput = string.Empty;

    [ObservableProperty]
    private bool isEditing;

    [ObservableProperty]
    private int cardId;

    [ObservableProperty]
    private string selectedDisplayAs = TextDisplayOption;

    [ObservableProperty]
    private string selectedColor = "#FF6B35"; // Default orange color

    [ObservableProperty]
    private CardColor? selectedColorObject;

    [ObservableProperty]
    private bool showSaveHint;

    public string Title => _resources[IsEditing ? "EditCardTitle" : "AddCardTitle"];
    public string SubTitle => _resources[IsEditing ? "EditCardTitle" : "AddCardSubtitle"];

    [ObservableProperty]
    private bool isPrivate;

    [ObservableProperty]
    private bool isPrivateOptionAvailable;

    public List<CardColor> AvailableColors { get; }

    private readonly List<CodeTypeOption> _allCodeTypes;

    public ObservableCollection<CodeTypeOption> CodeTypeOptions { get; } = [];

    [ObservableProperty]
    private CodeTypeOption? selectedCodeType;

    public AddCardViewModel(IDatabaseService databaseService,
        IUserPreferencesService userPreferencesService,
        IAppNavigationService navigationService,
        IDialogService dialogService,
        IBiometricService biometricService,
        ILocalizedResourcesProvider resources, IMessenger messenger)
    {
        _databaseService = databaseService;
        _userPreferencesService = userPreferencesService;
        _navigationService = navigationService;
        _dialogService = dialogService;
        _biometricService = biometricService;
        _resources = resources;
        AvailableColors = ColorDefinitions.Select(color =>
            new CardColor { Name = resources[color.Key], Value = color.Value }).ToList();
        _allCodeTypes = CodeTypeCatalog.CreateOptions(resources);
        messenger.Register<AddCardViewModel, CultureChangedMessage>(this, static (recipient, _) => recipient.RefreshTranslations());

        // Initialize with random color for new cards
        SelectRandomColor();
        UpdateCodeTypeOptions();

        _ = Init();
    }

    private async Task Init()
    {
        IsPrivateOptionAvailable = await _biometricService.IsAvailableAsync();
    }

    public void Init(int cardId)
    {
        CardId = cardId;
    }

    partial void OnCardIdChanged(int value)
    {
        if (value > 0)
        {
            IsEditing = true;
            _ = LoadCardAsync(value);
        }
        else
        {
            IsEditing = false;
        }
    }

    partial void OnIsEditingChanged(bool value)
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(SubTitle));
    }

    private void RefreshTranslations()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(SubTitle));
        for (var i = 0; i < AvailableColors.Count; i++)
        {
            AvailableColors[i].Name = _resources[ColorDefinitions[i].Key];
        }

        foreach (var option in _allCodeTypes)
        {
            option.RefreshTranslations();
        }
    }

    partial void OnSelectedColorObjectChanged(CardColor? oldValue, CardColor? newValue)
    {
        oldValue?.IsSelected = false;
        newValue?.IsSelected = true;
    }

    partial void OnCodeInputChanged(string value)
    {
        UpdateCodeTypeOptions();
    }

    partial void OnSelectedDisplayAsChanged(string value)
    {
        if (!_isUpdatingCodeTypeOptions && value is not null)
        {
            UpdateCodeTypeOptions();
        }
    }

    partial void OnSelectedCodeTypeChanged(CodeTypeOption? value)
    {
        // The carousel may briefly report a different or null item while its items change.
        if (_isUpdatingCodeTypeOptions || value is null || value.Format == SelectedDisplayAs)
        {
            return;
        }

        SelectedDisplayAs = value.Format;
    }

    [RelayCommand]
    private void SelectCodeType(CodeTypeOption option)
    {
        SelectedDisplayAs = option.Format;
    }

    // Shows only the types that can represent the current input. While typing, an incompatible
    // selection falls back to plain text; a loaded or scanned type is always kept.
    private void UpdateCodeTypeOptions()
    {
        var code = CodeInput?.Trim() ?? string.Empty;

        foreach (var option in _allCodeTypes)
        {
            option.IsValid = !option.IsBarcode || code.Length == 0 ||
                             BarCodeHelper.IsValidBarcodeFormat(code, option.BarcodeFormat);
            option.IsSample = code.Length == 0;
            option.PreviewValue = code.Length == 0 ? option.SampleValue : option.IsValid ? code : string.Empty;
        }

        var selected = _allCodeTypes.FirstOrDefault(option => option.Format == SelectedDisplayAs)
                       ?? _allCodeTypes[0];
        if (!selected.IsValid && !_keepSelectedCodeType)
        {
            selected = _allCodeTypes[0];
        }

        foreach (var option in _allCodeTypes)
        {
            option.IsSelected = option == selected;
        }

        var desired = _allCodeTypes.Where(option => option.IsValid || option.IsSelected).ToList();

        _isUpdatingCodeTypeOptions = true;
        try
        {
            // Move the selection first so the carousel never points at an item that is about to be removed.
            SelectedDisplayAs = selected.Format;
            SelectedCodeType = selected;

            if (!CodeTypeOptions.SequenceEqual(desired))
            {
                for (var i = CodeTypeOptions.Count - 1; i >= 0; i--)
                {
                    if (!desired.Contains(CodeTypeOptions[i]))
                    {
                        CodeTypeOptions.RemoveAt(i);
                    }
                }

                for (var i = 0; i < desired.Count; i++)
                {
                    if (i >= CodeTypeOptions.Count || CodeTypeOptions[i] != desired[i])
                    {
                        CodeTypeOptions.Insert(i, desired[i]);
                    }
                }
            }

            SelectedCodeType = selected;
        }
        finally
        {
            _isUpdatingCodeTypeOptions = false;
        }
    }

    private async Task LoadCardAsync(int id)
    {
        try
        {
            _originalCard = await _databaseService.GetCardAsync(id);
            if (_originalCard != null)
            {
                Name = _originalCard.Name;
                Description = _originalCard.Description ?? string.Empty;
                SelectedColor = _originalCard.Color ?? "#FF6B35"; // Default to orange if no color
                IsPrivate = _originalCard.IsPrivate;

                SelectedColorObject = AvailableColors.FirstOrDefault(c => c.Value == SelectedColor) ??
                                      AvailableColors.First();

                var hasBarcode = !string.IsNullOrEmpty(_originalCard.BarcodeData);
                var displayAs = hasBarcode
                    ? _originalCard.BarcodeFormat?.ToString() ?? string.Empty
                    : TextDisplayOption;
                ApplyCode(displayAs, _originalCard.BarcodeData ?? _originalCard.CustomCode ?? string.Empty);
            }
        }
        catch (Exception ex)
        {
            await _dialogService.DisplayAlert(_resources["CommonOops"], string.Format(_resources["CardLoadFailed"], ex.Message), _resources["CommonOK"]);
        }
    }

    [RelayCommand]
    private void SelectColor(CardColor color)
    {
        SelectedColorObject = color;
        SelectedColor = color.Value;
    }

    [RelayCommand]
    private Task OpenScanBarcodePage()
    {
        RegisterForBarcodeResult();
        return _navigationService.NavigateToScanBarCodePage();
    }

    private void RegisterForBarcodeResult()
    {
        if (WeakReferenceMessenger.Default.IsRegistered<BarcodeResult>(this))
        {
            return;
        }

        WeakReferenceMessenger.Default.Register<BarcodeResult>(this,
            (r, result) => ((AddCardViewModel)r).OnBarcodeReceived(result));
    }

    [RelayCommand]
    public async Task SetIsPrivateCardCommand(bool isPrivate)
    {
        bool reset = false;
        if (_cannotChangeIsPrivate)
        {
            //Force back to the original value
            OnPropertyChanged(nameof(IsPrivate));
            return;
        }

        _cannotChangeIsPrivate = true;

        bool shouldAuthenticate;
        if (_originalCard is not null && _originalCard.IsPrivate)
        {
            // If the original card is private, we need to authenticate if the new value is different
            shouldAuthenticate = _originalCard.IsPrivate != isPrivate;
        }
        else
        {
            // If the original card is not private, we only need to authenticate if the new value is true
            shouldAuthenticate = isPrivate;
        }

        if (shouldAuthenticate)
        {
            if (await _biometricService.IsAvailableAsync())
            {
                if (await _biometricService.AuthenticateAsync(_resources["CardPrivacyChangeAuthentication"]))
                {
                    //All good!
                    IsPrivate = isPrivate;
                }
                else
                {
                    reset = true;
                }
            }
            else
            {
                reset = true;
            }
        }

        if (reset)
        {
            //Force back to the original value
            OnPropertyChanged(nameof(IsPrivate));
        }

        _cannotChangeIsPrivate = false;
    }

    public void OnBarcodeReceived(BarcodeResult result)
    {
        WeakReferenceMessenger.Default.Unregister<BarcodeResult>(this);

        ApplyCode(result.Format.ToString(), result.Data);

        // Show save hint when barcode is received
        ShowSaveHintBriefly();
    }

    private void ShowSaveHintBriefly()
    {
        // Only show hint if hints are enabled in settings
        if (!_userPreferencesService.GetHintsEnabled())
        {
            return;
        }

        ShowSaveHint = true;
    }

    // Applies a loaded or scanned code without auto-falling back to text.
    private void ApplyCode(string format, string code)
    {
        AddCodeTypeIfMissing(format);

        _keepSelectedCodeType = true;
        try
        {
            SelectedDisplayAs = format;
            CodeInput = code;
            UpdateCodeTypeOptions();
        }
        finally
        {
            _keepSelectedCodeType = false;
        }
    }

    private void AddCodeTypeIfMissing(string format)
    {
        if (_allCodeTypes.All(option => option.Format != format))
        {
            _allCodeTypes.Add(CodeTypeCatalog.CreateUnknown(_resources, format));
        }
    }

    private void SelectRandomColor()
    {
        if (AvailableColors.Count > 0)
        {
            var random = new Random();
            var randomIndex = random.Next(AvailableColors.Count);
            var randomColor = AvailableColors[randomIndex];

            SelectedColor = randomColor.Value;
            SelectedColorObject = randomColor;
        }
    }

    [RelayCommand]
    private async Task SaveCardAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                await _dialogService.DisplayAlert(_resources["ValidationTitle"], _resources["ValidationNameRequired"], _resources["CommonOK"]);
                return;
            }

            var hasCode = !string.IsNullOrWhiteSpace(CodeInput);

            if (!hasCode)
            {
                await _dialogService.DisplayAlert(_resources["ValidationTitle"],
                    _resources["ValidationCodeRequired"], _resources["CommonOK"]);
                return;
            }

            var code = CodeInput.Trim();
            var isBarcode = SelectedDisplayAs != TextDisplayOption;
            if (isBarcode && !BarCodeHelper.IsValidBarcodeFormat(code, SelectedDisplayAs))
            {
                await _dialogService.DisplayAlert(_resources["ValidationTitle"],
                    string.Format(_resources["ValidationCodeInvalid"], SelectedCodeType?.Title ?? SelectedDisplayAs), _resources["CommonOK"]);
                return;
            }

            var card = new CustomerCard
            {
                Id = CardId,
                Name = Name.Trim(),
                Description = Description.Trim(),
                BarcodeData = isBarcode ? code : null,
                BarcodeFormat = isBarcode ? Enum.Parse<BarcodeFormat>(SelectedDisplayAs) : null,
                CustomCode = isBarcode ? null : code,
                Color = SelectedColor,
                IsFavorite = _originalCard?.IsFavorite ?? false,
                IsPrivate = IsPrivate
            };

            await _databaseService.SaveCardAsync(card);

            await _dialogService.DisplayAlert(_resources["SuccessTitle"],
                _resources[IsEditing ? "CardUpdated" : "CardSaved"], _resources["CommonOK"]);

            await _navigationService.GoBack();
        }
        catch (Exception ex)
        {
            await _dialogService.DisplayAlert(_resources["CardSaveErrorTitle"], string.Format(_resources["CardSaveFailed"], ex.Message), _resources["CommonOK"]);
        }
    }

    [RelayCommand]
    private Task CancelAsync() => _navigationService.GoBack();
}
