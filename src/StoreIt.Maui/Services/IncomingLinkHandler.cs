using Microsoft.Extensions.Logging;
using Polyglot;
using StoreIt.Core.Dialogs;
using StoreIt.Core.Sharing;
using StoreIt.Sharing.Services;

namespace StoreIt.Maui.Services;

public sealed class IncomingLinkHandler(
    ICardImportService importService,
    IDialogService dialogService,
    ILogger<IncomingLinkHandler> logger,
    ILocalizedResourcesProvider resources) : IIncomingLinkHandler
{
    public event EventHandler? CardsImported;

    public async Task HandleAsync(Uri link, CancellationToken cancellationToken = default)
    {
        try
        {
            var cards = await importService.ImportAsync(link, cancellationToken);
            CardsImported?.Invoke(this, EventArgs.Empty);
            var message = cards.Count == 1
                ? string.Format(resources["ImportedCardAddedOne"], cards[0].Name)
                : string.Format(resources["ImportedCardsAddedMany"], cards.Count);
            await dialogService.DisplayAlert(resources["ImportedCardAddedTitle"], message, resources["CommonOK"]);
        }
        catch (UnsupportedCardVersionException)
        {
            await dialogService.DisplayAlert(
                resources["SharedCardUpdateRequiredTitle"],
                resources["SharedCardUpdateRequiredMessage"],
                resources["CommonOK"]);
        }
        catch (InvalidCardPayloadException ex)
        {
            logger.LogWarning(ex, "Rejected invalid StoreIt import link");
            await dialogService.DisplayAlert(
                resources["ImportFailedTitle"],
                resources["InvalidSharedCardMessage"],
                resources["CommonOK"]);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not import StoreIt card link");
            await dialogService.DisplayAlert(
                resources["ImportFailedTitle"],
                resources["CardImportRetryMessage"],
                resources["CommonOK"]);
        }
    }
}
