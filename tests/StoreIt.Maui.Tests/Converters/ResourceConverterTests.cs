using System.Globalization;
using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using StoreIt.Maui.Converters;
using Xunit;

namespace StoreIt.Maui.Tests.Converters;

[Collection("MAUI application")]
public sealed class ResourceConverterTests : IDisposable
{
    private readonly Application? _previousApplication = Application.Current;
    private readonly Application _application = new();

    public ResourceConverterTests()
    {
        Application.Current = _application;
        _application.Resources["FavoriteColor"] = Colors.Gold;
        _application.Resources["UnfavoriteColor"] = Colors.SlateGray;
        _application.Resources["SelectionBackgroundLight"] = Colors.LightYellow;
        _application.Resources["UnselectedBackgroundLight"] = Colors.White;
        _application.Resources["SelectionBackgroundDark"] = Colors.DarkGreen;
        _application.Resources["UnselectedBackgroundDark"] = Colors.Black;
        _application.Resources["SelectionBorderLight"] = Colors.Orange;
        _application.Resources["UnselectedBorderLight"] = Colors.LightGray;
        _application.Resources["SelectionBorderDark"] = Colors.DarkOrange;
        _application.Resources["UnselectedBorderDark"] = Colors.DarkGray;
        _application.Resources["SelectionTextLight"] = Colors.Blue;
        _application.Resources["UnselectedTextLight"] = Colors.SlateBlue;
        _application.Resources["SelectionTextDark"] = Colors.Cyan;
        _application.Resources["UnselectedTextDark"] = Colors.LightCyan;
    }

    public void Dispose() => Application.Current = _previousApplication;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void BoolToColor_WithApplicationResources_ReturnsMatchingResource(bool favorite)
    {
        var converter = new BoolToColorConverter();

        var result = converter.Convert(favorite, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.Equal(favorite ? Colors.Gold : Colors.SlateGray, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("true")]
    public void BoolToColor_NotABoolean_ReturnsGray(object? value)
    {
        var converter = new BoolToColorConverter();

        var result = converter.Convert(value, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.Equal(Colors.Gray, result);
    }

    [Fact]
    public void BoolToColor_MissingResource_ThrowsInsteadOfHidingConfigurationError()
    {
        _application.Resources.Remove("FavoriteColor");
        var converter = new BoolToColorConverter();

        Assert.Throws<KeyNotFoundException>(() =>
            converter.Convert(true, typeof(Color), null, CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData(true, AppTheme.Light, "SelectionBackgroundLight")]
    [InlineData(false, AppTheme.Light, "UnselectedBackgroundLight")]
    [InlineData(true, AppTheme.Dark, "SelectionBackgroundDark")]
    [InlineData(false, AppTheme.Dark, "UnselectedBackgroundDark")]
    [InlineData(null, AppTheme.Dark, "UnselectedBackgroundDark")]
    public void CardTypeBackground_SelectionAndTheme_ReturnsMatchingResource(
        bool? selected, AppTheme theme, string expectedKey)
    {
        _application.UserAppTheme = theme;
        var converter = new BoolToCardTypeBackgroundConverter();

        var result = converter.Convert(selected, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.Equal(_application.Resources[expectedKey], result);
    }

    [Theory]
    [InlineData(true, AppTheme.Light, "SelectionBorderLight")]
    [InlineData(false, AppTheme.Light, "UnselectedBorderLight")]
    [InlineData(true, AppTheme.Dark, "SelectionBorderDark")]
    [InlineData(false, AppTheme.Dark, "UnselectedBorderDark")]
    public void CardTypeBorder_SelectionAndTheme_ReturnsMatchingResource(
        bool selected, AppTheme theme, string expectedKey)
    {
        _application.UserAppTheme = theme;
        var converter = new BoolToCardTypeBorderConverter();

        var result = converter.Convert(selected, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.Equal(_application.Resources[expectedKey], result);
    }

    [Theory]
    [InlineData(true, AppTheme.Light, "SelectionTextLight")]
    [InlineData(false, AppTheme.Light, "UnselectedTextLight")]
    [InlineData(true, AppTheme.Dark, "SelectionTextDark")]
    [InlineData(false, AppTheme.Dark, "UnselectedTextDark")]
    public void CardTypeTextColor_SelectionAndTheme_ReturnsMatchingResource(
        bool selected, AppTheme theme, string expectedKey)
    {
        _application.UserAppTheme = theme;
        var converter = new BoolToCardTypeTextColorConverter();

        var result = converter.Convert(selected, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.Equal(_application.Resources[expectedKey], result);
    }

    [Theory]
    [InlineData(true, AppTheme.Light, "SelectionBackgroundLight")]
    [InlineData(false, AppTheme.Light, "UnselectedBackgroundLight")]
    [InlineData(true, AppTheme.Dark, "SelectionBackgroundDark")]
    [InlineData(false, AppTheme.Dark, "UnselectedBackgroundDark")]
    public void ThemeBackground_SelectionAndTheme_ReturnsBrushWithMatchingColor(
        bool selected, AppTheme theme, string expectedKey)
    {
        _application.UserAppTheme = theme;
        var converter = new BoolToThemeBackgroundConverter();

        var result = converter.Convert(selected, typeof(Brush), null, CultureInfo.InvariantCulture);

        var brush = Assert.IsType<SolidColorBrush>(result);
        Assert.Equal(_application.Resources[expectedKey], brush.Color);
    }

    [Theory]
    [InlineData(true, AppTheme.Light, "SelectionBorderLight")]
    [InlineData(false, AppTheme.Light, "UnselectedBorderLight")]
    [InlineData(true, AppTheme.Dark, "SelectionBorderDark")]
    [InlineData(false, AppTheme.Dark, "UnselectedBorderDark")]
    public void ThemeBorder_SelectionAndTheme_ReturnsMatchingResource(
        bool selected, AppTheme theme, string expectedKey)
    {
        _application.UserAppTheme = theme;
        var converter = new BoolToThemeBorderConverter();

        var result = converter.Convert(selected, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.Equal(_application.Resources[expectedKey], result);
    }

    [Theory]
    [InlineData(true, AppTheme.Light, "SelectionTextLight")]
    [InlineData(false, AppTheme.Light, "UnselectedTextLight")]
    [InlineData(true, AppTheme.Dark, "SelectionTextDark")]
    [InlineData(false, AppTheme.Dark, "UnselectedTextDark")]
    public void ThemeTextColor_SelectionAndTheme_ReturnsMatchingResource(
        bool selected, AppTheme theme, string expectedKey)
    {
        _application.UserAppTheme = theme;
        var converter = new BoolToThemeTextColorConverter();

        var result = converter.Convert(selected, typeof(Color), null, CultureInfo.InvariantCulture);

        Assert.Equal(_application.Resources[expectedKey], result);
    }

    [Fact]
    public void ResourceConverters_WithoutApplication_ReturnGrayFallback()
    {
        Application.Current = null;
        IValueConverter[] colorConverters =
        [
            new BoolToColorConverter(),
            new BoolToCardTypeBackgroundConverter(),
            new BoolToCardTypeBorderConverter(),
            new BoolToCardTypeTextColorConverter(),
            new BoolToThemeBorderConverter(),
            new BoolToThemeTextColorConverter()
        ];

        foreach (var converter in colorConverters)
        {
            Assert.Equal(Colors.Gray, converter.Convert(true, typeof(Color), null, CultureInfo.InvariantCulture));
        }

        var background = new BoolToThemeBackgroundConverter();
        var result = background.Convert(true, typeof(Brush), null, CultureInfo.InvariantCulture);
        Assert.Equal(Colors.Gray, Assert.IsType<SolidColorBrush>(result).Color);
    }
}
