using Microsoft.Maui.ApplicationModel.DataTransfer;
using Polyglot;
using StoreIt.Core.Localization;
using StoreIt.Core.Models;
using StoreIt.Core.Sharing;
using StoreIt.Maui.Misc;
using StoreIt.Sharing.Models;
using StoreIt.Sharing.Services;

namespace StoreIt.Maui.Services;

public sealed class CardShareService(
    ICardSerializer serializer,
    IShare share,
    ILocalizedResourcesProvider resources,
    ILanguageService languageService) : ICardShareService
{
    public async Task ShareAsync(CustomerCard card, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(card);
        cancellationToken.ThrowIfCancellationRequested();
        var link = serializer.CreateLink(new CardShareData(
            card.Name,
            card.Description,
            card.BarcodeData,
            card.BarcodeFormat is { } format ? BarcodeFormatMapper.ToMaui(format).ToString() : null,
            card.CustomCode,
            card.Color,
            card.IsFavorite,
            card.IsPrivate), languageService.GetCurrentLanguage().CultureCode);
        await share.RequestAsync(new ShareTextRequest
        {
            Title = resources["SharedCardShareTitle"],
            Text = string.Format(resources["SharedCardShareMessage"], card.Name),
            Uri = link.AbsoluteUri
        });
        cancellationToken.ThrowIfCancellationRequested();
    }
}
