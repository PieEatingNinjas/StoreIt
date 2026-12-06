using Polyglot;
using StoreIt.Core.Models;
using ZXing;

namespace StoreIt.Core.Helpers;

public static class CodeTypeCatalog
{
    public const string TextFormat = "Text";

    // Returns fresh instances: options carry per-screen state (selection, preview).
    public static List<CodeTypeOption> CreateOptions(ILocalizedResourcesProvider resources) =>
    [
        new(resources) { Format = TextFormat, TitleKey = "CodeTypeText", SubtitleKey = "CodeTypeTextDescription", SampleValue = "ABC-123", BarcodeFormat = BarcodeFormat.QR_CODE },
        Barcode(resources, BarcodeFormat.QR_CODE, "CodeTypeQr", "CodeTypeQrDescription", "StoreIt", isSquare: true),
        Barcode(resources, BarcodeFormat.CODE_128, "CodeTypeCode128", "CodeTypeCode128Description", "ABC123456"),
        Barcode(resources, BarcodeFormat.EAN_13, "CodeTypeEan13", "CodeTypeEan13Description", "5901234123457"),
        Barcode(resources, BarcodeFormat.EAN_8, "CodeTypeEan8", "CodeTypeEan8Description", "96385074"),
        Barcode(resources, BarcodeFormat.CODE_39, "CodeTypeCode39", "CodeTypeCode39Description", "ABC123"),
        Barcode(resources, BarcodeFormat.UPC_A, "CodeTypeUpcA", "CodeTypeUpcADescription", "036000291452"),
        Barcode(resources, BarcodeFormat.UPC_E, "CodeTypeUpcE", "CodeTypeUpcEDescription", "01234565"),
        Barcode(resources, BarcodeFormat.CODE_93, "CodeTypeCode93", "CodeTypeCode93Description", "ABC123"),
        Barcode(resources, BarcodeFormat.CODABAR, "CodeTypeCodabar", "CodeTypeCodabarDescription", "123456"),
        Barcode(resources, BarcodeFormat.ITF, "CodeTypeItf", "CodeTypeItfDescription", "12345678"),
        Barcode(resources, BarcodeFormat.DATA_MATRIX, "CodeTypeDataMatrix", "CodeTypeDataMatrixDescription", "StoreIt", isSquare: true),
        Barcode(resources, BarcodeFormat.PDF_417, "CodeTypePdf417", "CodeTypePdf417Description", "StoreIt")
    ];

    public static CodeTypeOption CreateUnknown(ILocalizedResourcesProvider resources, string format) =>
        Enum.TryParse<BarcodeFormat>(format, out var barcodeFormat) && Enum.IsDefined(barcodeFormat)
            ? Barcode(resources, barcodeFormat, null, "CodeTypeRecognized", string.Empty)
            : new(resources) { Format = format, SubtitleKey = "CodeTypeRecognized", BarcodeFormat = BarcodeFormat.QR_CODE };

    private static CodeTypeOption Barcode(ILocalizedResourcesProvider resources, BarcodeFormat format, string? titleKey, string subtitleKey, string sample,
        bool isSquare = false) =>
        new(resources)
        {
            Format = format.ToString(),
            TitleKey = titleKey,
            SubtitleKey = subtitleKey,
            IsBarcode = true,
            IsSquare = isSquare,
            BarcodeFormat = format,
            SampleValue = sample
        };
}
