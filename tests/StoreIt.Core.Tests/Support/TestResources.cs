using System.Globalization;
using System.Resources;
using Polyglot;

namespace StoreIt.Core.Tests.Support;

internal static class TestResources
{
    public static LocalizedResourcesProvider Create(string culture = "nl")
    {
        var provider = new LocalizedResourcesProvider(
            new ResourceManager("StoreIt.Resources.Strings.AppResources", typeof(TestResources).Assembly));
        provider.UpdateCulture(CultureInfo.GetCultureInfo(culture));
        return provider;
    }
}
