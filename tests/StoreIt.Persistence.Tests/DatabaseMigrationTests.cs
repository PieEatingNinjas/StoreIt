using SQLite;
using Xunit;

namespace StoreIt.Persistence.Tests;

[Trait("Category", "Integration")]
public class DatabaseMigrationTests : IAsyncLifetime
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"storeit-migration-{Guid.NewGuid():N}.db3");
    private readonly SQLiteAsyncConnection _database;

    public DatabaseMigrationTests() => _database = new SQLiteAsyncConnection(_path);

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _database.CloseAsync();
        File.Delete(_path);
    }

    [Fact]
    public async Task InitializeAsync_LegacyDatabase_ConvertsFormatsAndPreservesOtherValues()
    {
        await CreateLegacyTableAsync();
        (string Legacy, string Current)[] formats =
        [
            ("Aztec", "AZTEC"), ("Codabar", "CODABAR"), ("Code39", "CODE_39"),
            ("Code93", "CODE_93"), ("Code128", "CODE_128"), ("DataMatrix", "DATA_MATRIX"),
            ("Ean8", "EAN_8"), ("Ean13", "EAN_13"), ("Itf", "ITF"), ("MaxiCode", "MAXICODE"),
            ("Pdf417", "PDF_417"), ("QrCode", "QR_CODE"), ("Rss14", "RSS_14"),
            ("RssExpanded", "RSS_EXPANDED"), ("UpcA", "UPC_A"), ("UpcE", "UPC_E"),
            ("UpcEanExtension", "UPC_EAN_EXTENSION"), ("Msi", "MSI"), ("Plessey", "PLESSEY"),
            ("Imb", "IMB"), ("PharmaCode", "PHARMA_CODE")
        ];

        foreach (var (legacy, _) in formats)
        {
            await _database.ExecuteAsync("INSERT INTO CustomerCards (BarcodeFormat) VALUES (?)", legacy);
        }

        await _database.ExecuteAsync("INSERT INTO CustomerCards (BarcodeFormat) VALUES (NULL), ('CODE_128'), ('Unknown')");
        await DatabaseMigrator.InitializeAsync(_database);

        for (var i = 0; i < formats.Length; i++)
        {
            Assert.Equal(formats[i].Current, await GetFormatAsync(i + 1));
        }

        Assert.Null(await GetFormatAsync(formats.Length + 1));
        Assert.Equal("CODE_128", await GetFormatAsync(formats.Length + 2));
        Assert.Equal("Unknown", await GetFormatAsync(formats.Length + 3));
        Assert.Equal(1, await VersionAsync());
        var columns = await _database.GetTableInfoAsync("CustomerCards");
        Assert.Contains(columns, column => column.Name == "CustomCode");
        Assert.Contains(columns, column => column.Name == "IsPrivate");
    }

    [Fact]
    public async Task InitializeAsync_NewDatabase_CreatesTablesAndRunsOnlyOnce()
    {
        await DatabaseMigrator.InitializeAsync(_database);
        await _database.ExecuteAsync("INSERT INTO CustomerCards (BarcodeFormat) VALUES ('Code128')");

        await DatabaseMigrator.InitializeAsync(_database);

        Assert.Equal("Code128", await GetFormatAsync(1));
        Assert.Equal(1, await VersionAsync());
        Assert.Equal(1, await _database.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM DatabaseVersion"));
    }

    [Fact]
    public async Task InitializeAsync_OlderCardSchema_PreservesCardData()
    {
        await _database.ExecuteAsync("""
            CREATE TABLE CustomerCards (
                Id INTEGER PRIMARY KEY AUTOINCREMENT, Name TEXT, Description TEXT,
                BarcodeData TEXT, BarcodeFormat TEXT, DateAdded INTEGER, LastUsed INTEGER,
                Color TEXT, IsFavorite INTEGER
            )
            """);
        await _database.ExecuteAsync("""
            INSERT INTO CustomerCards
                (Name, Description, BarcodeData, BarcodeFormat, DateAdded, LastUsed, Color, IsFavorite)
            VALUES ('Test', 'Description', '12345678', 'Ean8', 638000000000000000, 638000000000000001, '#123456', 1)
            """);

        await DatabaseMigrator.InitializeAsync(_database);

        var card = await _database.Table<CustomerCardRow>().FirstAsync();
        Assert.Equal("Test", card.Name);
        Assert.Equal("Description", card.Description);
        Assert.Equal("12345678", card.BarcodeData);
        Assert.Equal("EAN_8", card.BarcodeFormat);
        Assert.Equal(638000000000000000, card.DateAdded.Ticks);
        Assert.Equal(638000000000000001, card.LastUsed.Ticks);
        Assert.Equal("#123456", card.Color);
        Assert.True(card.IsFavorite);
        Assert.False(card.IsPrivate);
        Assert.Null(card.CustomCode);
    }

    [Fact]
    public async Task InitializeAsync_MigrationFails_RollsBackChangesAndCanRetry()
    {
        await CreateLegacyTableAsync();
        await _database.ExecuteAsync("INSERT INTO CustomerCards (BarcodeFormat) VALUES ('Codabar'), ('Code39')");
        await _database.ExecuteAsync("""
            CREATE TRIGGER FailMigration BEFORE UPDATE ON CustomerCards
            WHEN OLD.BarcodeFormat = 'Code39'
            BEGIN SELECT RAISE(ABORT, 'Migration failed'); END
            """);

        await Assert.ThrowsAsync<SQLiteException>(() => DatabaseMigrator.InitializeAsync(_database));

        Assert.Equal("Codabar", await GetFormatAsync(1));
        Assert.Equal("Code39", await GetFormatAsync(2));
        Assert.Equal(0, await _database.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'DatabaseVersion'"));
        Assert.DoesNotContain(await _database.GetTableInfoAsync("CustomerCards"), column => column.Name == "CustomCode");

        await _database.ExecuteAsync("DROP TRIGGER FailMigration");
        await DatabaseMigrator.InitializeAsync(_database);
        Assert.Equal("CODABAR", await GetFormatAsync(1));
        Assert.Equal("CODE_39", await GetFormatAsync(2));
        Assert.Equal(1, await VersionAsync());
        Assert.Contains(await _database.GetTableInfoAsync("CustomerCards"), column => column.Name == "CustomCode");
    }

    [Fact]
    public async Task InitializeAsync_FutureDatabaseVersion_ThrowsWithoutChangingData()
    {
        await CreateLegacyTableAsync();
        await _database.ExecuteAsync("INSERT INTO CustomerCards (BarcodeFormat) VALUES ('Code128')");
        await _database.ExecuteAsync("CREATE TABLE DatabaseVersion (Version INTEGER NOT NULL PRIMARY KEY)");
        await _database.ExecuteAsync("INSERT INTO DatabaseVersion (Version) VALUES (2)");

        await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseMigrator.InitializeAsync(_database));

        Assert.Equal("Code128", await GetFormatAsync(1));
        Assert.Equal(2, await VersionAsync());
        Assert.DoesNotContain(await _database.GetTableInfoAsync("CustomerCards"), column => column.Name == "CustomCode");
    }

    [Fact]
    public async Task InitializeAsync_ConcurrentCalls_RunMigrationOnce()
    {
        await CreateLegacyTableAsync();
        await _database.ExecuteAsync("INSERT INTO CustomerCards (BarcodeFormat) VALUES ('Ean13')");

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => DatabaseMigrator.InitializeAsync(_database)));

        Assert.Equal("EAN_13", await GetFormatAsync(1));
        Assert.Equal(1, await _database.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM DatabaseVersion"));
    }

    private Task CreateLegacyTableAsync() =>
        _database.ExecuteAsync("CREATE TABLE CustomerCards (Id INTEGER PRIMARY KEY AUTOINCREMENT, BarcodeFormat TEXT)");

    private Task<string?> GetFormatAsync(int id) =>
        _database.ExecuteScalarAsync<string?>("SELECT BarcodeFormat FROM CustomerCards WHERE Id = ?", id);

    private Task<int> VersionAsync() =>
        _database.ExecuteScalarAsync<int>("SELECT MAX(Version) FROM DatabaseVersion");
}
