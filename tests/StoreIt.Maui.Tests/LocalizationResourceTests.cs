using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using StoreIt.Resources.Strings;
using Xunit;

namespace StoreIt.Maui.Tests;

public sealed class LocalizationResourceTests
{
    [Fact]
    public void Resources_InventoryKeys_ArePresentInAllLanguages()
    {
        using var stream = typeof(LocalizationResourceTests).Assembly.GetManifestResourceStream("localization-inventory.csv");
        Assert.NotNull(stream);
        using var reader = new StreamReader(stream);
        var inventory = new HashSet<string>(StringComparer.Ordinal);
        reader.ReadLine();
        while (reader.ReadLine() is { } line)
        {
            var match = Regex.Match(line, "^\"([A-Za-z][A-Za-z0-9]*)\",");
            Assert.True(match.Success, $"Invalid inventory row: {line}");
            if (line.Contains("src/StoreIt.Maui/Platforms/iOS/Info.plist:", StringComparison.Ordinal))
            {
                continue;
            }

            Assert.True(inventory.Add(match.Groups[1].Value), $"Duplicate key: {match.Groups[1].Value}");
        }

        var english = GetResources(CultureInfo.InvariantCulture);
        var dutch = GetResources(CultureInfo.GetCultureInfo("nl"));
        var french = GetResources(CultureInfo.GetCultureInfo("fr"));
        Assert.Equal(inventory.Order(), english.Keys.Order());
        Assert.Equal(inventory.Order(), dutch.Keys.Order());
        Assert.Equal(inventory.Order(), french.Keys.Order());
        Assert.All(english, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Value), entry.Key));
        Assert.All(dutch, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Value), entry.Key));
        Assert.All(french, entry => Assert.False(string.IsNullOrWhiteSpace(entry.Value), entry.Key));
    }

    [Fact]
    public void Resources_Translations_PreserveValidFormatPlaceholders()
    {
        var english = GetResources(CultureInfo.InvariantCulture);
        var dutch = GetResources(CultureInfo.GetCultureInfo("nl"));
        var french = GetResources(CultureInfo.GetCultureInfo("fr"));

        foreach (var (key, value) in english)
        {
            Assert.True(dutch.TryGetValue(key, out var translation), $"Missing Dutch resource: {key}");
            Assert.True(french.TryGetValue(key, out var frenchTranslation), $"Missing French resource: {key}");
            CompositeFormat.Parse(value);
            CompositeFormat.Parse(translation);
            CompositeFormat.Parse(frenchTranslation);
            Assert.Equal(Placeholders(value), Placeholders(translation));
            Assert.Equal(Placeholders(value), Placeholders(frenchTranslation));
        }
    }

    [Theory]
    [InlineData("nl-BE", "Instellingen")]
    [InlineData("fr-FR", "Paramètres")]
    [InlineData("de-DE", "Settings")]
    public void ResourceManager_ParentOrUnsupportedCulture_UsesExpectedFallback(string culture, string expected)
    {
        Assert.Equal(expected, AppResources.ResourceManager.GetString("SettingsTitle", CultureInfo.GetCultureInfo(culture)));
    }

    [Theory]
    [InlineData("en")]
    [InlineData("nl")]
    [InlineData("fr")]
    public void InfoPlist_PermissionDescriptions_AreLocalized(string language)
    {
        var assembly = typeof(LocalizationResourceTests).Assembly;
        using var plist = assembly.GetManifestResourceStream("iOS.Info.plist");
        Assert.NotNull(plist);
        var keys = XDocument.Load(plist).Descendants("key")
            .Select(element => element.Value)
            .Where(key => key.StartsWith("NS", StringComparison.Ordinal) &&
                          key.EndsWith("UsageDescription", StringComparison.Ordinal))
            .Order()
            .ToArray();
        Assert.NotEmpty(keys);

        using var strings = assembly.GetManifestResourceStream($"iOS.{language}.InfoPlist.strings");
        Assert.NotNull(strings);
        using var reader = new StreamReader(strings);
        var matches = Regex.Matches(reader.ReadToEnd(), "^\"(NS[^\"]+UsageDescription)\"\\s*=\\s*\"([^\"]+)\"\\s*;", RegexOptions.Multiline);
        Assert.Equal(keys, matches.Select(match => match.Groups[1].Value).Order());
    }

    [Theory]
    [InlineData("en")]
    [InlineData("nl")]
    [InlineData("fr")]
    public void NativeControl_StringsMatchInventory(string language)
    {
        using var stream = typeof(LocalizationResourceTests).Assembly.GetManifestResourceStream($"iOS.{language}.Localizable.strings");
        Assert.NotNull(stream);
        using var reader = new StreamReader(stream);
        var strings = Regex.Matches(reader.ReadToEnd(), "^\"([^\"]+)\"\\s*=\\s*\"([^\"]+)\"\\s*;", RegexOptions.Multiline)
            .ToDictionary(match => match.Groups[1].Value, match => match.Groups[2].Value);
        var culture = language == "en" ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(language);
        var resources = GetResources(culture);

        Assert.Equal(resources["OpenStoreItControlName"], strings["Open StoreIt"]);
        Assert.Equal(resources["OpenStoreItControlDescription"], strings["Open StoreIt to see your cards."]);
        Assert.Equal(resources["OpenStoreItIntentDescription"], strings["Opens the StoreIt app."]);
    }

    private static Dictionary<string, string> GetResources(CultureInfo culture)
    {
        var resourceSet = AppResources.ResourceManager.GetResourceSet(culture, true, false);
        Assert.NotNull(resourceSet);
        return resourceSet.Cast<DictionaryEntry>()
            .ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!, StringComparer.Ordinal);
    }

    private static int[] Placeholders(string value) =>
        Regex.Matches(value, @"(?<!\{)\{(\d+)(?:[^{}]*)\}")
            .Select(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture))
            .Distinct()
            .Order()
            .ToArray();
}
