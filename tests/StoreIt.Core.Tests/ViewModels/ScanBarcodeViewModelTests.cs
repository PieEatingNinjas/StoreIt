using CommunityToolkit.Mvvm.Messaging;
using Moq;
using StoreIt.Core.Navigation;
using StoreIt.Core.Tests.Support;
using StoreIt.Maui.ViewModels;
using ZXing;

namespace StoreIt.Core.Tests.ViewModels;

[Collection("Barcode messaging")]
public sealed class ScanBarcodeViewModelTests : IDisposable
{
    private readonly Mock<IAppNavigationService> _navigation = new();
    private readonly FakeUIThreadDispatcher _dispatcher = new();
    private readonly List<BarcodeResult> _received = [];

    public ScanBarcodeViewModelTests()
    {
        WeakReferenceMessenger.Default.Register<BarcodeResult>(this, (_, result) => _received.Add(result));
    }

    public void Dispose() => WeakReferenceMessenger.Default.UnregisterAll(this);

    [Theory]
    [InlineData(BarcodeFormat.QR_CODE)]
    [InlineData(BarcodeFormat.EAN_13)]
    public async Task OnBarcodeDetected_FirstScan_SendsFormatAndDataOnUIThreadThenNavigatesBack(BarcodeFormat format)
    {
        var viewModel = new ScanBarcodeViewModel(_navigation.Object, _dispatcher);
        var data = new CardFaker().Generate().CustomCode ?? throw new InvalidOperationException("Missing test code");

        viewModel.OnBarcodeDetected(data, format);
        await _dispatcher.PendingAction;

        var result = Assert.Single(_received);
        Assert.Equal(data, result.Data);
        Assert.Equal(format, result.Format);
        Assert.False(viewModel.IsScanning);
        Assert.Equal(1, _dispatcher.InvocationCount);
        _navigation.Verify(service => service.GoBack(), Times.Once);
    }

    [Fact]
    public async Task OnBarcodeDetected_DuplicateCallback_KeepsFirstScanAndNavigatesOnlyOnce()
    {
        var viewModel = new ScanBarcodeViewModel(_navigation.Object, _dispatcher);

        viewModel.OnBarcodeDetected("First", BarcodeFormat.QR_CODE);
        viewModel.OnBarcodeDetected("Second", BarcodeFormat.CODE_128);
        await _dispatcher.PendingAction;

        Assert.Equal("First", Assert.Single(_received).Data);
        Assert.Equal("First", viewModel.ScannedData);
        Assert.Equal(BarcodeFormat.QR_CODE, viewModel.ScannedFormat);
        Assert.Equal(1, _dispatcher.InvocationCount);
        _navigation.Verify(service => service.GoBack(), Times.Once);
    }

    [Fact]
    public async Task OnBarcodeDetected_EmptyValue_DoesNotPublishOrNavigate()
    {
        var viewModel = new ScanBarcodeViewModel(_navigation.Object, _dispatcher);

        viewModel.OnBarcodeDetected("", BarcodeFormat.QR_CODE);
        await _dispatcher.PendingAction;

        Assert.Empty(_received);
        _navigation.Verify(service => service.GoBack(), Times.Never);
    }

    [Fact]
    public async Task Cancel_NavigatesBackWithoutPublishingBarcode()
    {
        var viewModel = new ScanBarcodeViewModel(_navigation.Object, _dispatcher);

        await viewModel.CancelCommand.ExecuteAsync(null);

        Assert.Empty(_received);
        _navigation.Verify(service => service.GoBack(), Times.Once);
        Assert.Equal(0, _dispatcher.InvocationCount);
    }
}
