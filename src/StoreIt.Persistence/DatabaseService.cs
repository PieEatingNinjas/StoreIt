using System.Diagnostics.CodeAnalysis;
using SQLite;
using StoreIt.Core.Models;
using StoreIt.Core.Persistence;
using ZXing;

namespace StoreIt.Persistence;

public class DatabaseService : IDatabaseService, IAsyncDisposable
{
    private readonly string _databasePath;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private SQLiteAsyncConnection? _database;
    private bool _disposed;

    public DatabaseService(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        _databasePath = databasePath;
    }

    private async Task<SQLiteAsyncConnection> GetDatabaseAsync()
    {
        await _initializationLock.WaitAsync();
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_database is not null)
            {
                return _database;
            }

            var database = new SQLiteAsyncConnection(_databasePath);
            try
            {
                await DatabaseMigrator.InitializeAsync(database);
            }
            catch
            {
                await database.CloseAsync();
                throw;
            }

            _database = database;
            return database;
        }
        finally
        {
            _initializationLock.Release();
        }
    }

    public async Task<List<CustomerCard>> GetCardsAsync(CardSortMode sortMode = CardSortMode.LastAccessed)
    {
        var database = await GetDatabaseAsync();
        return [.. (await database.Table<CustomerCardRow>().OrderByMode(sortMode).ToListAsync()).Select(Map).OfType<CustomerCard>()];
    }

    public async Task<CustomerCard?> GetCardAsync(int id)
    {
        var raw = await GetCardRowAsync(id);

        return Map(raw);
    }

    [return: NotNullIfNotNull(nameof(raw))]
    private CustomerCard? Map(CustomerCardRow? raw)
    {
        if (raw == null)
        {
            return null;
        }

        return new CustomerCard
        {
            Id = raw.Id,
            Name = raw.Name,
            Description = raw.Description,
            BarcodeData = raw.BarcodeData,
            BarcodeFormat = raw.BarcodeFormat != null ? Enum.Parse<BarcodeFormat>(raw.BarcodeFormat) : null,
            DateAdded = raw.DateAdded,
            LastUsed = raw.LastUsed,
            Color = raw.Color,
            IsFavorite = raw.IsFavorite,
            IsPrivate = raw.IsPrivate,
            CustomCode = raw.CustomCode
        };
    }

    private CustomerCardRow Map(CustomerCard card)
    {
        return new CustomerCardRow
        {
            Id = card.Id,
            Name = card.Name,
            Description = card.Description,
            BarcodeData = card.BarcodeData,
            BarcodeFormat = card.BarcodeFormat?.ToString(),
            DateAdded = card.DateAdded,
            LastUsed = card.LastUsed,
            Color = card.Color,
            IsFavorite = card.IsFavorite,
            IsPrivate = card.IsPrivate,
            CustomCode = card.CustomCode
        };
    }

    private async Task<CustomerCardRow?> GetCardRowAsync(int id)
    {
        var database = await GetDatabaseAsync();
        return await database.Table<CustomerCardRow>()
            .Where(c => c.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task<int> SaveCardAsync(CustomerCard card)
    {
        var database = await GetDatabaseAsync();

        if (card.Id != 0)
        {
            return await database.UpdateAsync(Map(card));
        }
        else
        {
            card.DateAdded = DateTime.Now;
            card.LastUsed = DateTime.Now;
            var row = Map(card);
            var affected = await database.InsertAsync(row);
            card.Id = row.Id;
            return affected;
        }
    }

    public async Task<int> DeleteCardAsync(CustomerCard card)
    {
        var database = await GetDatabaseAsync();
        return await database.DeleteAsync(Map(card));
    }

    public async Task<int> UpdateLastUsedAsync(int cardId)
    {
        var database = await GetDatabaseAsync();
        var card = await GetCardRowAsync(cardId);
        if (card != null)
        {
            card.LastUsed = DateTime.Now;
            return await database.UpdateAsync(card);
        }
        return 0;
    }

    public async ValueTask DisposeAsync()
    {
        await _initializationLock.WaitAsync();
        try
        {
            if (_disposed)
            {
                return;
            }

            if (_database is not null)
            {
                await _database.CloseAsync();
                _database = null;
            }

            _disposed = true;
        }
        finally
        {
            _initializationLock.Release();
        }

        GC.SuppressFinalize(this);
    }
}
