using ZXing;
using MauiBarcodeFormat = ZXing.Net.Maui.BarcodeFormat;

namespace StoreIt.Maui.Misc;

internal static class BarcodeFormatMapper
{
    public static BarcodeFormat ToZXing(MauiBarcodeFormat format) => format switch
    {
        MauiBarcodeFormat.QrCode => BarcodeFormat.QR_CODE,
        MauiBarcodeFormat.DataMatrix => BarcodeFormat.DATA_MATRIX,
        MauiBarcodeFormat.Pdf417 => BarcodeFormat.PDF_417,
        MauiBarcodeFormat.Code128 => BarcodeFormat.CODE_128,
        MauiBarcodeFormat.Code39 => BarcodeFormat.CODE_39,
        MauiBarcodeFormat.Code93 => BarcodeFormat.CODE_93,
        MauiBarcodeFormat.Ean13 => BarcodeFormat.EAN_13,
        MauiBarcodeFormat.Ean8 => BarcodeFormat.EAN_8,
        MauiBarcodeFormat.UpcA => BarcodeFormat.UPC_A,
        MauiBarcodeFormat.UpcE => BarcodeFormat.UPC_E,
        MauiBarcodeFormat.Codabar => BarcodeFormat.CODABAR,
        MauiBarcodeFormat.Itf => BarcodeFormat.ITF,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported scanned barcode format.")
    };

    public static MauiBarcodeFormat ToMaui(BarcodeFormat format) => format switch
    {
        BarcodeFormat.QR_CODE => MauiBarcodeFormat.QrCode,
        BarcodeFormat.DATA_MATRIX => MauiBarcodeFormat.DataMatrix,
        BarcodeFormat.PDF_417 => MauiBarcodeFormat.Pdf417,
        BarcodeFormat.CODE_128 => MauiBarcodeFormat.Code128,
        BarcodeFormat.CODE_39 => MauiBarcodeFormat.Code39,
        BarcodeFormat.CODE_93 => MauiBarcodeFormat.Code93,
        BarcodeFormat.EAN_13 => MauiBarcodeFormat.Ean13,
        BarcodeFormat.EAN_8 => MauiBarcodeFormat.Ean8,
        BarcodeFormat.UPC_A => MauiBarcodeFormat.UpcA,
        BarcodeFormat.UPC_E => MauiBarcodeFormat.UpcE,
        BarcodeFormat.CODABAR => MauiBarcodeFormat.Codabar,
        BarcodeFormat.ITF => MauiBarcodeFormat.Itf,
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported barcode format.")
    };
}
