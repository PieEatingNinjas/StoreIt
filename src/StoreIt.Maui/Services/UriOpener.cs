using StoreIt.Core.Misc;

namespace StoreIt.Services;
public class UriOpener : IUriOpener
{
    public Task OpenAsync(Uri uri)
    {
        return Browser.Default.OpenAsync(uri);
    }
}