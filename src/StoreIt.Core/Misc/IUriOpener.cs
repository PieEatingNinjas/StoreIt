namespace StoreIt.Core.Misc;

public interface IUriOpener
{
    Task OpenAsync(Uri uri);
}
