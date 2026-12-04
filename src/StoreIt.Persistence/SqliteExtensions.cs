using SQLite;
using StoreIt.Core.Models;

namespace StoreIt.Persistence;

public static class SqliteExtensions
{
    public static AsyncTableQuery<CustomerCardRow> OrderByMode(this AsyncTableQuery<CustomerCardRow> query, CardSortMode sortMode) =>
        sortMode switch
        {
            CardSortMode.NameAscending => query.OrderByDescending(c => c.IsFavorite)
                                               .ThenBy(c => c.Name)
                                               .ThenBy(c => c.Id),
            CardSortMode.NameDescending => query.OrderByDescending(c => c.IsFavorite)
                                                .ThenByDescending(c => c.Name)
                                                .ThenBy(c => c.Id),
            _ => query.OrderByDescending(c => c.IsFavorite)
                      .ThenByDescending(c => c.LastUsed)
                      .ThenBy(c => c.Id),
        };
}
