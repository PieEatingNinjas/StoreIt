using SQLite;

namespace StoreIt.Persistence;

internal static class DatabaseMigrator
{
    private const int CurrentVersion = 1;

    public static Task InitializeAsync(SQLiteAsyncConnection database) =>
        database.RunInTransactionAsync(connection =>
        {
            connection.Execute("CREATE TABLE IF NOT EXISTS DatabaseVersion (Version INTEGER NOT NULL PRIMARY KEY)");
            var version = connection.ExecuteScalar<int>("SELECT COALESCE(MAX(Version), 0) FROM DatabaseVersion");
            if (version > CurrentVersion)
            {
                throw new InvalidOperationException($"Database version {version} is newer than supported version {CurrentVersion}.");
            }

            if (version < 1)
            {
                connection.CreateTable<CustomerCardRow>();
                MigrateBarcodeFormats(connection);
                connection.Execute("INSERT INTO DatabaseVersion (Version) VALUES (?)", 1);
            }
        });

    private static void MigrateBarcodeFormats(SQLiteConnection connection)
    {
        (string Legacy, string Current)[] formats =
        [
            ("Aztec", "AZTEC"),
            ("Codabar", "CODABAR"),
            ("Code39", "CODE_39"),
            ("Code93", "CODE_93"),
            ("Code128", "CODE_128"),
            ("DataMatrix", "DATA_MATRIX"),
            ("Ean8", "EAN_8"),
            ("Ean13", "EAN_13"),
            ("Itf", "ITF"),
            ("MaxiCode", "MAXICODE"),
            ("Pdf417", "PDF_417"),
            ("QrCode", "QR_CODE"),
            ("Rss14", "RSS_14"),
            ("RssExpanded", "RSS_EXPANDED"),
            ("UpcA", "UPC_A"),
            ("UpcE", "UPC_E"),
            ("UpcEanExtension", "UPC_EAN_EXTENSION"),
            ("Msi", "MSI"),
            ("Plessey", "PLESSEY"),
            ("Imb", "IMB"),
            ("PharmaCode", "PHARMA_CODE")
        ];

        foreach (var (legacy, current) in formats)
        {
            connection.Execute(
                $"UPDATE CustomerCards SET {nameof(CustomerCardRow.BarcodeFormat)} = ? WHERE {nameof(CustomerCardRow.BarcodeFormat)} = ? COLLATE BINARY",
                current, legacy);
        }
    }
}
