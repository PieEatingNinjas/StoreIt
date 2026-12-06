using CommunityToolkit.Mvvm.ComponentModel;
using Polyglot;
using ZXing;

namespace StoreIt.Core.Models;

public partial class CodeTypeOption(ILocalizedResourcesProvider resources) : ObservableObject
{
    public required string Format { get; init; }
    public string? TitleKey { get; init; }
    public required string SubtitleKey { get; init; }
    public string Title => TitleKey is null ? Format : resources[TitleKey];
    public string Subtitle => resources[SubtitleKey];
    public bool IsBarcode { get; init; }
    public bool IsSquare { get; init; }

    public BarcodeFormat BarcodeFormat { get; init; } = BarcodeFormat.QR_CODE;
    public string SampleValue { get; init; } = string.Empty;

    public double PreviewWidth => IsSquare ? 90 : 220;

    public bool IsText => !IsBarcode;

    public string StatusText => IsSample ? resources["CodeTypeSample"] : IsValid ? string.Empty : resources["CodeTypeIncompatible"];

    public void RefreshTranslations()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Subtitle));
        OnPropertyChanged(nameof(StatusText));
    }

    [ObservableProperty]
    private string previewValue = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private bool isSample;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private bool isValid = true;

    [ObservableProperty]
    private bool isSelected;
}
