using StoreIt.Core.Helpers;
using StoreIt.Maui.Misc;
using Xunit;
using ZXing;
using MauiBarcodeFormat = ZXing.Net.Maui.BarcodeFormat;

namespace StoreIt.Maui.Tests;

public class BarcodeFormatTests
{
    [Theory]
    [InlineData(MauiBarcodeFormat.QrCode, BarcodeFormat.QR_CODE)]
    [InlineData(MauiBarcodeFormat.DataMatrix, BarcodeFormat.DATA_MATRIX)]
    [InlineData(MauiBarcodeFormat.Pdf417, BarcodeFormat.PDF_417)]
    [InlineData(MauiBarcodeFormat.Code128, BarcodeFormat.CODE_128)]
    [InlineData(MauiBarcodeFormat.Code39, BarcodeFormat.CODE_39)]
    [InlineData(MauiBarcodeFormat.Code93, BarcodeFormat.CODE_93)]
    [InlineData(MauiBarcodeFormat.Ean13, BarcodeFormat.EAN_13)]
    [InlineData(MauiBarcodeFormat.Ean8, BarcodeFormat.EAN_8)]
    [InlineData(MauiBarcodeFormat.UpcA, BarcodeFormat.UPC_A)]
    [InlineData(MauiBarcodeFormat.UpcE, BarcodeFormat.UPC_E)]
    [InlineData(MauiBarcodeFormat.Codabar, BarcodeFormat.CODABAR)]
    [InlineData(MauiBarcodeFormat.Itf, BarcodeFormat.ITF)]
    public void ToZXing_SupportedScan_MapsToCoreFormat(MauiBarcodeFormat scanned, BarcodeFormat expected)
    {
        Assert.Equal(expected, BarcodeFormatMapper.ToZXing(scanned));
        Assert.Equal(scanned, BarcodeFormatMapper.ToMaui(expected));
    }

    [Fact]
    public void ToZXing_CombinedFormats_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BarcodeFormatMapper.ToZXing(MauiBarcodeFormat.QrCode | MauiBarcodeFormat.Code128));
    }

    [Theory]
    [InlineData("CODE_128", BarcodeFormat.CODE_128)]
    [InlineData("ean_13", BarcodeFormat.EAN_13)]
    [InlineData("QrCode", BarcodeFormat.QR_CODE)]
    [InlineData("Code128", BarcodeFormat.QR_CODE)]
    [InlineData("123456", BarcodeFormat.QR_CODE)]
    [InlineData("1", BarcodeFormat.QR_CODE)]
    [InlineData(null, BarcodeFormat.QR_CODE)]
    public void ParseStoredFormat_UsesCoreNamesOrQrFallback(string? stored, BarcodeFormat expected)
    {
        Assert.Equal(expected, BarCodeHelper.ParseStoredFormat(stored));
    }

    [Fact]
    public void CreateOptions_BarcodeSamples_AreValidForTheirFormats()
    {
        foreach (var option in CodeTypeCatalog.CreateOptions(new Polyglot.LocalizedResourcesProvider(StoreIt.Resources.Strings.AppResources.ResourceManager)).Where(option => option.IsBarcode))
        {
            Assert.True(BarCodeHelper.IsValidBarcodeFormat(option.SampleValue, option.Format), option.Format);
        }
    }

    [Theory]
    [InlineData("1234567890123", "EAN_13", true)]
    [InlineData("123456789012", "EAN_13", false)]
    [InlineData("hello", "QR_CODE", true)]
    [InlineData("hello", "Code128", false)]
    [InlineData("", "QR_CODE", false)]
    public void IsValidBarcodeFormat_ChecksCoreFormatAndInput(string value, string format, bool expected)
    {
        Assert.Equal(expected, BarCodeHelper.IsValidBarcodeFormat(value, format));
    }
}
