using StoreIt.Core.Models;

namespace StoreIt.Core.Sharing;

public interface ICardShareService
{
    Task ShareAsync(CustomerCard card, CancellationToken cancellationToken = default);
}
