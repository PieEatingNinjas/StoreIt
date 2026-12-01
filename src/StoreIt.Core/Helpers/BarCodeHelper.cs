using ZXing;

namespace StoreIt.Core.Helpers;

public static class BarCodeHelper
{
    public static List<string> GetSupportedBarcodeFormats()
    {
        return
        [
            nameof(BarcodeFormat.CODE_128),
            nameof(BarcodeFormat.CODE_39),
            nameof(BarcodeFormat.CODE_93),
            nameof(BarcodeFormat.EAN_13),
            nameof(BarcodeFormat.EAN_8),
            nameof(BarcodeFormat.UPC_A),
            nameof(BarcodeFormat.UPC_E),
            nameof(BarcodeFormat.CODABAR),
            nameof(BarcodeFormat.ITF),
            nameof(BarcodeFormat.QR_CODE),
            nameof(BarcodeFormat.DATA_MATRIX),
            nameof(BarcodeFormat.PDF_417)
        ];
    }

    public static BarcodeFormat ParseStoredFormat(string? value) =>
        Enum.TryParse<BarcodeFormat>(value, ignoreCase: true, out var format) &&
        Enum.IsDefined(format) &&
        string.Equals(value, format.ToString(), StringComparison.OrdinalIgnoreCase)
            ? format
            : BarcodeFormat.QR_CODE;

    public static bool IsValidBarcodeFormat(string input, string type) =>
        Enum.TryParse<BarcodeFormat>(type, out var format) &&
        string.Equals(type, format.ToString(), StringComparison.Ordinal) &&
        IsValidBarcodeFormat(input, format);

    public static bool IsValidBarcodeFormat(string input, BarcodeFormat format)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        return format switch
        {
            BarcodeFormat.CODE_128 => input.Length >= 1,
            BarcodeFormat.CODE_39 => input.All(c =>
                "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%".Contains(c)),
            BarcodeFormat.CODE_93 => input.All(c =>
                "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-. $/+%".Contains(c)),
            BarcodeFormat.EAN_13 => input.All(char.IsDigit) && input.Length == 13,
            BarcodeFormat.EAN_8 => input.All(char.IsDigit) && input.Length == 8,
            BarcodeFormat.UPC_A => input.All(char.IsDigit) && input.Length == 12,
            BarcodeFormat.UPC_E => input.All(char.IsDigit) && (input.Length == 6 || input.Length == 8),
            BarcodeFormat.CODABAR => input.All(c => "0123456789-$:/.+".Contains(c)),
            BarcodeFormat.ITF => input.All(char.IsDigit) && input.Length % 2 == 0,
            BarcodeFormat.QR_CODE => input.Length >= 1,
            BarcodeFormat.DATA_MATRIX => input.Length >= 1,
            BarcodeFormat.PDF_417 => input.Length >= 1,
            _ => false
        };
    }
}