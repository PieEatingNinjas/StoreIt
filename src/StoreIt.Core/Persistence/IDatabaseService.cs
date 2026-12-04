using StoreIt.Core.Models;

namespace StoreIt.Core.Persistence;

public interface IDatabaseService
{
    Task<int> DeleteCardAsync(CustomerCard card);
    Task<CustomerCard?> GetCardAsync(int id);
    Task<List<CustomerCard>> GetCardsAsync(CardSortMode sortMode = CardSortMode.LastAccessed);
    Task<int> SaveCardAsync(CustomerCard card);
    Task<int> SaveCardsAsync(IReadOnlyCollection<CustomerCard> cards, CancellationToken cancellationToken = default);
    Task<int> UpdateLastUsedAsync(int cardId);
}
