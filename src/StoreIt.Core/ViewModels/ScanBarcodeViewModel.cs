using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using StoreIt.Core.Misc;
using StoreIt.Core.Navigation;
using ZXing;

namespace StoreIt.Maui.ViewModels;

public partial class ScanBarcodeViewModel : ObservableObject
{
    private readonly IAppNavigationService _navigationService;
    private readonly IUIThreadDispatcher _uiThreadDispatcher;

    [ObservableProperty]
    private bool isScanning = true;

    [ObservableProperty]
    private string? scannedData;

    [ObservableProperty]
    private BarcodeFormat? scannedFormat;

    [RelayCommand]
    private Task Cancel() => _navigationService.GoBack();

    private Task Accept()
    {
        if (!string.IsNullOrEmpty(ScannedData) && ScannedFormat is { } format)
        {
            WeakReferenceMessenger.Default.Send(new BarcodeResult
            {
                Data = ScannedData,
                Format = format
            });
            return _navigationService.GoBack();
        }

        return Task.CompletedTask;
    }

    public void OnBarcodeDetected(string value, BarcodeFormat format)
    {
        if (IsScanning)
        {
            IsScanning = false;
            ScannedData = value;
            ScannedFormat = format;
            _uiThreadDispatcher.InvokeAsync(() => Accept());
        }
    }

    public ScanBarcodeViewModel(IAppNavigationService appNavigationService, IUIThreadDispatcher uiThreadDispatcher)
    {
        _navigationService = appNavigationService;
        _uiThreadDispatcher = uiThreadDispatcher;
    }
}

public class BarcodeResult
{
    public string Data { get; set; } = string.Empty;
    public BarcodeFormat Format { get; set; }
}