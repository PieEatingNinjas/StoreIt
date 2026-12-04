using StoreIt.Core.Helpers;
using ZXing;
using ZXing.Common;

namespace StoreIt.Maui.Controls;

// Encodes the barcode itself (size-independent, exceptions caught) and draws it, so an unusual value,
// format or recycled cell size can never crash the app the way BarcodeGeneratorView can.
public class SafeBarcodeView : ContentView
{
    public static readonly BindableProperty FormatProperty =
        BindableProperty.Create(nameof(Format), typeof(BarcodeFormat), typeof(SafeBarcodeView),
            BarcodeFormat.QR_CODE, propertyChanged: OnChanged);

    public static readonly BindableProperty ValueProperty =
        BindableProperty.Create(nameof(Value), typeof(string), typeof(SafeBarcodeView),
            string.Empty, propertyChanged: OnChanged);

    private readonly BarcodeDrawable _drawable = new();
    private readonly GraphicsView _graphicsView;

    public SafeBarcodeView()
    {
        _graphicsView = new GraphicsView { Drawable = _drawable, BackgroundColor = Colors.White };
        Content = _graphicsView;
    }

    public BarcodeFormat Format
    {
        get => (BarcodeFormat)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
    }

    public string Value
    {
        get => (string)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((SafeBarcodeView)bindable).Update();

    private void Update()
    {
        _drawable.Matrix = Encode(Value ?? string.Empty, Format);
        _graphicsView.Invalidate();
    }

    private static BitMatrix? Encode(string value, BarcodeFormat format)
    {
        if (!BarCodeHelper.IsValidBarcodeFormat(value, format))
        {
            return null;
        }

        try
        {
            var hints = new Dictionary<EncodeHintType, object> { [EncodeHintType.MARGIN] = 0 };
            return new MultiFormatWriter().encode(value, format, 0, 0, hints);
        }
        catch (Exception)
        {
            // Value not encodable in this format (e.g. checksum or capacity); show nothing instead of crashing.
            return null;
        }
    }

}
