using System.Globalization;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using StoreIt.Maui.Converters;
using Xunit;
using ZXing;

namespace StoreIt.Maui.Tests.Converters;

public sealed class ValueConverterTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData(" ", true)]
    [InlineData("Membership", true)]
    [InlineData(123, true)]
    public void IsStringNotNullOrEmpty_ChecksStringRepresentation(object? value, bool expected)
    {
        var converter = new IsStringNotNullOrEmptyConverter();

        var result = converter.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(true, "★")]
    [InlineData(false, "☆")]
    [InlineData(null, "")]
    [InlineData("true", "")]
    public void BoolToStar_BooleanOrInvalidInput_ReturnsExpectedSymbol(object? value, string expected)
    {
        var converter = new BoolToStarConverter();

        var result = converter.Convert(value, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(null, false)]
    [InlineData("true", false)]
    public void InverseBool_BooleanOrInvalidInput_ReturnsExpectedValue(object? value, bool expected)
    {
        var converter = new InverseBoolConverter();

        var result = converter.Convert(value, typeof(bool), null, CultureInfo.InvariantCulture);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("CODE_128", BarcodeFormat.CODE_128)]
    [InlineData("ean_13", BarcodeFormat.EAN_13)]
    [InlineData("unknown", BarcodeFormat.QR_CODE)]
    [InlineData(null, BarcodeFormat.QR_CODE)]
    public void StringToBarcodeFormat_StoredValue_ParsesOrUsesQrFallback(string? value, BarcodeFormat expected)
    {
        var converter = new StringToBarcodeFormatConverter();

        var result = converter.Convert(value, typeof(BarcodeFormat), null, CultureInfo.InvariantCulture);

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(BarcodeFormat.CODE_128, "CODE_128")]
    [InlineData(null, null)]
    public void StringToBarcodeFormat_ConvertBack_ReturnsStoredName(BarcodeFormat? value, string? expected)
    {
        var converter = new StringToBarcodeFormatConverter();

        var result = converter.ConvertBack(value, typeof(string), null, CultureInfo.InvariantCulture);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void CardColorValueToBrush_HexColor_ReturnsColoredBrush()
    {
        var converter = new CardColorValueToBrushConverter();

        var result = converter.Convert("#6495ED", typeof(Brush), null, CultureInfo.InvariantCulture);

        Assert.Equal(Colors.CornflowerBlue, Assert.IsType<SolidColorBrush>(result).Color);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(123)]
    public void CardColorValueToBrush_NotAString_ReturnsTransparentBrush(object? value)
    {
        var converter = new CardColorValueToBrushConverter();

        var result = converter.Convert(value, typeof(Brush), null, CultureInfo.InvariantCulture);

        Assert.Equal(Colors.Transparent, Assert.IsType<SolidColorBrush>(result).Color);
    }
}
