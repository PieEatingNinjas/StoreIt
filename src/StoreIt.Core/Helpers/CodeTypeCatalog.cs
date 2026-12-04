using StoreIt.Core.Models;
using ZXing;

namespace StoreIt.Core.Helpers;

public static class CodeTypeCatalog
{
    public const string TextFormat = "Text";

    // Returns fresh instances: options carry per-screen state (selection, preview).
    public static List<CodeTypeOption> CreateOptions() =>
    [
        new() { Format = TextFormat, Title = "Alleen tekst", Subtitle = "Geen barcode. Ideaal voor toegangs- of pincodes", SampleValue = "ABC-123", BarcodeFormat = BarcodeFormat.QR_CODE },
        Barcode(BarcodeFormat.QR_CODE, "QR-code", "Vierkante code, past bij bijna alles", "StoreIt", isSquare: true),
        Barcode(BarcodeFormat.CODE_128, "Code 128", "Gangbaar op klantenkaarten (letters en cijfers)", "ABC123456"),
        Barcode(BarcodeFormat.EAN_13, "EAN-13", "Winkelbarcode met 13 cijfers", "5901234123457"),
        Barcode(BarcodeFormat.EAN_8, "EAN-8", "Korte winkelbarcode met 8 cijfers", "96385074"),
        Barcode(BarcodeFormat.CODE_39, "Code 39", "Hoofdletters en cijfers, vaak op lidkaarten", "ABC123"),
        Barcode(BarcodeFormat.UPC_A, "UPC-A", "Amerikaanse winkelbarcode met 12 cijfers", "036000291452"),
        Barcode(BarcodeFormat.UPC_E, "UPC-E", "Korte Amerikaanse winkelbarcode", "01234565"),
        Barcode(BarcodeFormat.CODE_93, "Code 93", "Compacte barcode met hoofdletters en cijfers", "ABC123"),
        Barcode(BarcodeFormat.CODABAR, "Codabar", "Bibliotheek- en lidkaarten", "123456"),
        Barcode(BarcodeFormat.ITF, "ITF", "Even aantal cijfers, vaak op verpakkingen", "12345678"),
        Barcode(BarcodeFormat.DATA_MATRIX, "Data Matrix", "Kleine vierkante code", "StoreIt", isSquare: true),
        Barcode(BarcodeFormat.PDF_417, "PDF417", "Brede gestapelde code, bv. tickets", "StoreIt")
    ];

    public static CodeTypeOption CreateUnknown(string format) =>
        Enum.TryParse<BarcodeFormat>(format, out var barcodeFormat) && Enum.IsDefined(barcodeFormat)
            ? Barcode(barcodeFormat, format, "Herkend formaat", string.Empty)
            : new() { Format = format, Title = format, Subtitle = "Herkend formaat", BarcodeFormat = BarcodeFormat.QR_CODE };

    private static CodeTypeOption Barcode(BarcodeFormat format, string title, string subtitle, string sample,
        bool isSquare = false) =>
        new()
        {
            Format = format.ToString(),
            Title = title,
            Subtitle = subtitle,
            IsBarcode = true,
            IsSquare = isSquare,
            BarcodeFormat = format,
            SampleValue = sample
        };
}
