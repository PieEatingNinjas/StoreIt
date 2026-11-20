using Bogus;
using SQLite;
using StoreIt.Core.Models;
using ZXing;

namespace StoreIt.Persistence.Tests;

[Trait("Category", "Integration")]
public sealed class DatabaseServiceTests : IAsyncLifetime
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"storeit-storage-{Guid.NewGuid():N}.db3");
    private readonly DatabaseService _service;
    private readonly Faker<CustomerCard> _cards = new Faker<CustomerCard>()
        .UseSeed(42)
        .RuleFor(card => card.Name, faker => faker.Company.CompanyName())
        .RuleFor(card => card.Description, faker => faker.Lorem.Sentence())
        .RuleFor(card => card.CustomCode, faker => faker.Random.Replace("MEM-########"))
        .RuleFor(card => card.Color, "#2196F3");

    public DatabaseServiceTests() => _service = new DatabaseService(_path);

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await _service.DisposeAsync();
        File.Delete(_path);
    }

    [Fact]
    public async Task GetCards_NewDatabase_CreatesEmptyStorage()
    {
        var cards = await _service.GetCardsAsync();

        Assert.Empty(cards);
        Assert.True(File.Exists(_path));
    }

    [Fact]
    public async Task SaveCards_ImportedCards_PreservesFieldsAndCreatesNewRows()
    {
        var existing = _cards.Generate();
        await _service.SaveCardAsync(existing);
        var cards = _cards.Generate(2);
        cards[0].Id = existing.Id;
        cards[0].BarcodeData = "5901234123457";
        cards[0].BarcodeFormat = BarcodeFormat.EAN_13;
        cards[0].IsPrivate = true;
        cards[1].IsFavorite = true;

        var count = await _service.SaveCardsAsync(cards);
        var saved = await _service.GetCardsAsync();

        Assert.Equal(2, count);
        Assert.Equal(3, saved.Count);
        var imported = Assert.Single(saved, card => card.Name == cards[0].Name);
        Assert.NotEqual(existing.Id, imported.Id);
        Assert.Equal(BarcodeFormat.EAN_13, imported.BarcodeFormat);
        Assert.True(imported.IsPrivate);
        Assert.NotEqual(default, imported.DateAdded);
        Assert.Equal(imported.DateAdded, imported.LastUsed);
        Assert.True(Assert.Single(saved, card => card.Name == cards[1].Name).IsFavorite);
    }

    [Fact]
    public async Task SaveCards_InsertFails_RollsBackEntireBatch()
    {
        await _service.GetCardsAsync();
        var connection = new SQLiteAsyncConnection(_path);
        await connection.ExecuteAsync(
            "CREATE TRIGGER RejectImport BEFORE INSERT ON CustomerCards WHEN NEW.Name = 'reject' BEGIN SELECT RAISE(ABORT, 'rejected'); END");
        await connection.CloseAsync();
        var cards = _cards.Generate(2);
        cards[1].Name = "reject";

        await Assert.ThrowsAsync<SQLiteException>(() => _service.SaveCardsAsync(cards));

        Assert.Empty(await _service.GetCardsAsync());
    }

    [Fact]
    public async Task SaveCards_CancelledBeforeStart_DoesNotWrite()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _service.SaveCardsAsync(_cards.Generate(1), cancellation.Token));

        Assert.Empty(await _service.GetCardsAsync());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task SaveCard_NewCard_RoundTripsAllFields(bool barcode, bool privateAndFavorite)
    {
        var card = _cards.Generate();
        card.IsPrivate = privateAndFavorite;
        card.IsFavorite = privateAndFavorite;
        card.BarcodeData = barcode ? "5901234123457" : null;
        card.BarcodeFormat = barcode ? BarcodeFormat.EAN_13 : null;
        card.CustomCode = barcode ? null : card.CustomCode;
        card.Color = barcode ? null : card.Color;

        var affected = await _service.SaveCardAsync(card);
        var loaded = Assert.IsType<CustomerCard>(await _service.GetCardAsync(card.Id));

        Assert.Equal(1, affected);
        Assert.True(card.Id > 0);
        Assert.Equal(card.Id, loaded.Id);
        Assert.Equal(card.Name, loaded.Name);
        Assert.Equal(card.Description, loaded.Description);
        Assert.Equal(card.CustomCode, loaded.CustomCode);
        Assert.Equal(card.BarcodeData, loaded.BarcodeData);
        Assert.Equal(card.BarcodeFormat, loaded.BarcodeFormat);
        Assert.Equal(card.Color, loaded.Color);
        Assert.Equal(card.IsPrivate, loaded.IsPrivate);
        Assert.Equal(card.IsFavorite, loaded.IsFavorite);
        Assert.NotEqual(default, card.DateAdded);
        Assert.NotEqual(default, card.LastUsed);
        Assert.Equal(card.DateAdded.Ticks, loaded.DateAdded.Ticks);
        Assert.Equal(card.LastUsed.Ticks, loaded.LastUsed.Ticks);
    }

    [Fact]
    public async Task SaveCard_ExistingCard_UpdatesWithoutDuplicatingOrResettingTimestamps()
    {
        var card = _cards.Generate();
        await _service.SaveCardAsync(card);
        var originalId = card.Id;
        var dateAdded = card.DateAdded;
        var lastUsed = card.LastUsed;
        card.Name = "Updated membership";
        card.Description = "Updated description";
        card.CustomCode = null;
        card.BarcodeData = "5901234123457";
        card.BarcodeFormat = BarcodeFormat.EAN_13;
        card.Color = "#FF6B35";
        card.IsPrivate = true;
        card.IsFavorite = true;

        var affected = await _service.SaveCardAsync(card);
        var loaded = Assert.Single(await _service.GetCardsAsync());

        Assert.Equal(1, affected);
        Assert.Equal(originalId, loaded.Id);
        Assert.Equal(card.Name, loaded.Name);
        Assert.Equal(card.Description, loaded.Description);
        Assert.Null(loaded.CustomCode);
        Assert.Equal(card.BarcodeData, loaded.BarcodeData);
        Assert.Equal(card.BarcodeFormat, loaded.BarcodeFormat);
        Assert.Equal(card.Color, loaded.Color);
        Assert.True(loaded.IsPrivate);
        Assert.True(loaded.IsFavorite);
        Assert.Equal(dateAdded.Ticks, loaded.DateAdded.Ticks);
        Assert.Equal(lastUsed.Ticks, loaded.LastUsed.Ticks);
    }

    [Fact]
    public async Task DeleteCard_ExistingCard_RemovesOnlyRequestedCard()
    {
        var cards = _cards.Generate(2);
        await _service.SaveCardAsync(cards[0]);
        await _service.SaveCardAsync(cards[1]);

        var affected = await _service.DeleteCardAsync(cards[0]);

        Assert.Equal(1, affected);
        Assert.Null(await _service.GetCardAsync(cards[0].Id));
        Assert.Equal(cards[1].Id, Assert.Single(await _service.GetCardsAsync()).Id);
    }

    [Fact]
    public async Task GetAndDeleteCard_MissingCard_ReturnsNullAndZero()
    {
        var loaded = await _service.GetCardAsync(42);
        var deleted = await _service.DeleteCardAsync(new CustomerCard { Id = 42 });

        Assert.Null(loaded);
        Assert.Equal(0, deleted);
        Assert.Empty(await _service.GetCardsAsync());
    }

    [Fact]
    public async Task UpdateLastUsed_ExistingCard_ChangesOnlyItsLastUsedTimestamp()
    {
        var cards = _cards.Generate(2);
        foreach (var card in cards)
        {
            await _service.SaveCardAsync(card);
            card.LastUsed = new DateTime(2000, 1, 1);
            await _service.SaveCardAsync(card);
        }

        var affected = await _service.UpdateLastUsedAsync(cards[0].Id);
        var updated = Assert.IsType<CustomerCard>(await _service.GetCardAsync(cards[0].Id));
        var untouched = Assert.IsType<CustomerCard>(await _service.GetCardAsync(cards[1].Id));

        Assert.Equal(1, affected);
        Assert.True(updated.LastUsed > cards[0].LastUsed);
        Assert.Equal(cards[0].DateAdded.Ticks, updated.DateAdded.Ticks);
        Assert.Equal(cards[0].Name, updated.Name);
        Assert.Equal(cards[0].CustomCode, updated.CustomCode);
        Assert.Equal(cards[1].LastUsed.Ticks, untouched.LastUsed.Ticks);
    }

    [Fact]
    public async Task UpdateLastUsed_MissingCard_ReturnsZeroWithoutInserting()
    {
        var affected = await _service.UpdateLastUsedAsync(42);

        Assert.Equal(0, affected);
        Assert.Empty(await _service.GetCardsAsync());
    }

    [Theory]
    [InlineData(CardSortMode.LastAccessed, new[] { 0, 2, 3, 1, 4 })]
    [InlineData(CardSortMode.NameAscending, new[] { 2, 0, 1, 4, 3 })]
    [InlineData(CardSortMode.NameDescending, new[] { 0, 2, 3, 1, 4 })]
    public async Task GetCards_SortMode_PrioritizesFavoritesAndUsesIdToBreakTies(
        CardSortMode mode, int[] expectedOrder)
    {
        var cards = _cards.Generate(5);
        string[] names = ["Zulu", "Alpha", "Alpha", "Zulu", "Alpha"];
        int[] lastUsedYears = [2001, 2004, 2000, 2005, 2004];
        for (var index = 0; index < cards.Count; index++)
        {
            var card = cards[index];
            card.Name = names[index];
            card.IsFavorite = index is 0 or 2;
            await _service.SaveCardAsync(card);
            card.LastUsed = new DateTime(lastUsedYears[index], 1, 1);
            await _service.SaveCardAsync(card);
        }

        var loaded = await _service.GetCardsAsync(mode);

        Assert.Equal(expectedOrder.Select(index => cards[index].Id), loaded.Select(card => card.Id));
    }

    [Fact]
    public async Task GetCard_ReopenedDatabase_PreservesSavedData()
    {
        var card = _cards.Generate();
        await _service.SaveCardAsync(card);
        await _service.DisposeAsync();

        await using var reopened = new DatabaseService(_path);
        var loaded = Assert.IsType<CustomerCard>(await reopened.GetCardAsync(card.Id));

        Assert.Equal(card.Name, loaded.Name);
        Assert.Equal(card.CustomCode, loaded.CustomCode);
        Assert.Equal(card.Id, Assert.Single(await reopened.GetCardsAsync()).Id);
    }

    [Fact]
    public async Task GetCards_ConcurrentFirstAccess_InitializesStorageOnce()
    {
        var results = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => _service.GetCardsAsync()));

        Assert.All(results, cards => Assert.Empty(cards));
        var card = _cards.Generate();
        await _service.SaveCardAsync(card);
        Assert.Equal(card.Id, Assert.Single(await _service.GetCardsAsync()).Id);
    }

    [Fact]
    public async Task GetCard_LegacyDatabase_MigratesBeforeMappingStoredBarcodeFormat()
    {
        var database = new SQLiteAsyncConnection(_path);
        try
        {
            await database.CreateTableAsync<CustomerCardRow>();
            await database.ExecuteAsync("""
                INSERT INTO CustomerCards
                    (Id, Name, BarcodeData, BarcodeFormat, IsPrivate, IsFavorite)
                VALUES (42, 'Legacy membership', '5901234123457', 'Ean13', 1, 1)
                """);
        }
        finally
        {
            await database.CloseAsync();
        }

        var loaded = Assert.IsType<CustomerCard>(await _service.GetCardAsync(42));

        Assert.Equal(BarcodeFormat.EAN_13, loaded.BarcodeFormat);
        Assert.Equal("5901234123457", loaded.BarcodeData);
        Assert.Equal("Legacy membership", loaded.Name);
        Assert.True(loaded.IsPrivate);
        Assert.True(loaded.IsFavorite);
    }

    [Fact]
    public async Task GetCards_FailedInitialization_CanRetryAfterDatabaseIsRepaired()
    {
        var database = new SQLiteAsyncConnection(_path);
        try
        {
            await database.ExecuteAsync("CREATE TABLE DatabaseVersion (Version INTEGER NOT NULL PRIMARY KEY)");
            await database.ExecuteAsync("INSERT INTO DatabaseVersion (Version) VALUES (2)");
        }
        finally
        {
            await database.CloseAsync();
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.GetCardsAsync());

        try
        {
            await database.ExecuteAsync("DELETE FROM DatabaseVersion");
        }
        finally
        {
            await database.CloseAsync();
        }

        Assert.Empty(await _service.GetCardsAsync());
        var card = _cards.Generate();
        await _service.SaveCardAsync(card);
        Assert.Equal(card.Id, Assert.Single(await _service.GetCardsAsync()).Id);
    }

    [Fact]
    public async Task Dispose_UninitializedService_DoesNotCreateDatabaseAndRejectsFurtherUse()
    {
        await _service.DisposeAsync();
        await _service.DisposeAsync();

        Assert.False(File.Exists(_path));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => _service.GetCardsAsync());
    }
}
