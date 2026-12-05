namespace StoreIt.Core.Sharing;

public interface IIncomingLinkHandler
{
    event EventHandler? CardsImported;

    Task HandleAsync(Uri link, CancellationToken cancellationToken = default);
}
