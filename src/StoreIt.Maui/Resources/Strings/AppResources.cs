using System.Resources;

namespace StoreIt.Resources.Strings;

public static class AppResources
{
    public static ResourceManager ResourceManager { get; } =
        new("StoreIt.Resources.Strings.AppResources", typeof(AppResources).Assembly);
}
