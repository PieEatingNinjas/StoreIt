using StoreIt.Sharing.Models;

namespace StoreIt.Sharing.Services;

public interface ICardSerializer
{
    Uri CreateLink(CardShareData card, string language = "nl");
    IReadOnlyList<CardShareData> Deserialize(Uri link);
}
