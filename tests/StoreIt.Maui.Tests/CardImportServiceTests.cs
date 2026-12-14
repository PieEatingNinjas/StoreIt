using System.Globalization;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Moq;
using Polyglot;
using StoreIt.Core.Dialogs;
using StoreIt.Core.Localization;
using StoreIt.Core.Models;
using StoreIt.Core.Persistence;
using StoreIt.Core.Preferences;
using StoreIt.Maui.Services;
using StoreIt.Sharing.Models;
using StoreIt.Sharing.Services;
using Xunit;
using ZXing;

namespace StoreIt.Maui.Tests;

public sealed class CardImportServiceTests
{
    [Fact]
    public async Task ImportAsync_ValidLink_PersistsAllCardsOnce()
    {
        var serializer = new CardSerializer();
        var store = new RecordingImportStore();
        var sut = new CardImportService(serializer, store);
        var expected = new CardShareData(
            "Delhaize", "Loyalty", null, null, "123456", "#FF6B35", true, false);

        var result = await sut.ImportAsync(serializer.CreateLink(expected));

        result.Should().ContainSingle().Which.Should().Be(expected);
        store.SavedBatches.Should().ContainSingle();
        store.SavedBatches[0].Should().Equal(expected);
    }

    [Fact]
    public async Task ImportAsync_InvalidLink_DoesNotPersist()
    {
        var store = new RecordingImportStore();
        var sut = new CardImportService(new CardSerializer(), store);

        var act = () => sut.ImportAsync(new Uri("https://store-it.bull-it.be/import/?d=invalid"));

        await act.Should().ThrowAsync<InvalidCardPayloadException>();
        store.SavedBatches.Should().BeEmpty();
    }

    [Fact]
    public async Task ShareAndImport_BarcodeCard_PreservesFormatAndFields()
    {
        var card = new CustomerCard
        {
            Name = "Delhaize",
            Description = "Loyalty",
            BarcodeData = "5901234123457",
            BarcodeFormat = BarcodeFormat.EAN_13,
            Color = "#FF6B35",
            IsPrivate = true,
            IsFavorite = true
        };
        var serializer = new CardSerializer();
        var share = new RecordingShare();
        var database = new RecordingDatabase();
        var import = new CardImportService(serializer, new DatabaseCardImportStore(database));

        var resources = new Polyglot.LocalizedResourcesProvider(StoreIt.Resources.Strings.AppResources.ResourceManager);
        resources.UpdateCulture(System.Globalization.CultureInfo.GetCultureInfo("nl"));
        var languages = Mock.Of<ILanguageService>(service => service.GetCurrentLanguage() == AppLanguage.Dutch);
        await new CardShareService(serializer, share, resources, languages).ShareAsync(card);
        var request = Assert.IsType<ShareTextRequest>(share.Request);
        request.Text.Should().Be("Ik deel \"Delhaize\" met je via StoreIt.");
        request.Uri.Should().NotBeNullOrEmpty();
        request.Text.Should().NotContain(request.Uri!);
        await import.ImportAsync(new Uri(request.Uri!));

        var saved = Assert.Single(database.Cards);
        Assert.Equal(card.Name, saved.Name);
        Assert.Equal(card.Description, saved.Description);
        Assert.Equal(card.BarcodeData, saved.BarcodeData);
        Assert.Equal(card.BarcodeFormat, saved.BarcodeFormat);
        Assert.Equal(card.Color, saved.Color);
        Assert.True(saved.IsPrivate);
        Assert.True(saved.IsFavorite);
    }

    [Theory]
    [InlineData("nl", "fr", false, "Carte ajoutée", "La carte Test a été ajoutée.")]
    [InlineData("en", "nl", false, "Kaart toegevoegd", "Kaart Test toegevoegd.")]
    [InlineData("fr", "en", false, "Card added", "Card Test added.")]
    [InlineData("nl", "en", true, "Card added", "Card Test added.")]
    public async Task ShareAndHandleImport_PreservesRecipientLanguage(
        string senderLanguage, string recipientLanguage, bool legacyLink, string expectedTitle, string expectedMessage)
    {
        var sender = AppLanguage.All.Single(language => language.CultureCode == senderLanguage);
        var recipient = AppLanguage.All.Single(language => language.CultureCode == recipientLanguage);
        var senderLanguages = Mock.Of<ILanguageService>(service => service.GetCurrentLanguage() == sender);
        var recipientManager = new Mock<ILocalizationManager>();
        recipientManager.Setup(manager => manager.GetUserCulture(It.IsAny<CultureInfo?>()))
            .Returns(CultureInfo.GetCultureInfo(recipientLanguage));
        var recipientLanguages = new LanguageService(recipientManager.Object, Mock.Of<IUserPreferencesService>(),
            NullLogger<LanguageService>.Instance);
        var recipientResources = new LocalizedResourcesProvider(StoreIt.Resources.Strings.AppResources.ResourceManager);
        recipientResources.UpdateCulture(CultureInfo.GetCultureInfo(recipientLanguage));
        var dialogs = new Mock<IDialogService>();
        var serializer = new CardSerializer();
        var share = new RecordingShare();
        var database = new RecordingDatabase();
        var importer = new CardImportService(serializer, new DatabaseCardImportStore(database));
        var handler = new IncomingLinkHandler(importer, dialogs.Object, NullLogger<IncomingLinkHandler>.Instance, recipientResources);
        var notifications = 0;
        handler.CardsImported += (_, _) => notifications++;
        var card = new CustomerCard { Name = "Test", CustomCode = "123", Color = "#FF6B35" };

        await new CardShareService(serializer, share, recipientResources, senderLanguages).ShareAsync(card);
        var link = Assert.IsType<string>(Assert.IsType<ShareTextRequest>(share.Request).Uri);
        Assert.EndsWith($"&lang={senderLanguage}", link);
        if (legacyLink)
        {
            link = link[..link.LastIndexOf("&lang=", StringComparison.Ordinal)];
        }

        await handler.HandleAsync(new Uri(link));

        var imported = Assert.Single(database.Cards);
        Assert.Equal(card.Name, imported.Name);
        Assert.Equal(card.CustomCode, imported.CustomCode);
        Assert.Equal(1, notifications);
        dialogs.Verify(dialog => dialog.DisplayAlert(expectedTitle, expectedMessage, "OK"), Times.Once);
        Assert.Equal(recipient, recipientLanguages.GetCurrentLanguage());
        recipientManager.Verify(manager => manager.UpdateUserCulture(It.IsAny<CultureInfo>()), Times.Never);
    }

    [Theory]
    [InlineData("nl")]
    [InlineData("en")]
    [InlineData("fr")]
    public async Task ShareAsync_UsesCurrentAppLanguageInImportableLink(string language)
    {
        var selectedLanguage = AppLanguage.All.Single(option => option.CultureCode == language);
        var languages = Mock.Of<ILanguageService>(service => service.GetCurrentLanguage() == selectedLanguage);
        var serializer = new CardSerializer();
        var share = new RecordingShare();
        var resources = new Polyglot.LocalizedResourcesProvider(StoreIt.Resources.Strings.AppResources.ResourceManager);
        var card = new CustomerCard { Name = "Card", CustomCode = "123", Color = "#FF6B35" };

        await new CardShareService(serializer, share, resources, languages).ShareAsync(card);

        var request = Assert.IsType<ShareTextRequest>(share.Request);
        var link = new Uri(Assert.IsType<string>(request.Uri));
        link.Query.Should().EndWith($"&lang={language}");
        serializer.Deserialize(link).Should().ContainSingle().Which.CustomCode.Should().Be("123");
    }

    [Fact]
    public async Task ShareAsync_WhenLanguageChanges_UsesNewLanguage()
    {
        var languages = new Mock<ILanguageService>();
        languages.SetupSequence(service => service.GetCurrentLanguage())
            .Returns(AppLanguage.Dutch)
            .Returns(AppLanguage.French);
        var share = new RecordingShare();
        var resources = new Polyglot.LocalizedResourcesProvider(StoreIt.Resources.Strings.AppResources.ResourceManager);
        var service = new CardShareService(new CardSerializer(), share, resources, languages.Object);
        var card = new CustomerCard { Name = "Card", CustomCode = "123", Color = "#FF6B35" };

        await service.ShareAsync(card);
        Assert.EndsWith("&lang=nl", Assert.IsType<ShareTextRequest>(share.Request).Uri);
        await service.ShareAsync(card);

        Assert.EndsWith("&lang=fr", Assert.IsType<ShareTextRequest>(share.Request).Uri);
    }

    private sealed class RecordingShare : IShare
    {
        public ShareTextRequest? Request { get; private set; }

        public Task RequestAsync(ShareTextRequest request)
        {
            Request = request;
            return Task.CompletedTask;
        }

        public Task RequestAsync(ShareFileRequest request) => throw new NotSupportedException();
        public Task RequestAsync(ShareMultipleFilesRequest request) => throw new NotSupportedException();
    }

    private sealed class RecordingDatabase : IDatabaseService
    {
        public IReadOnlyCollection<CustomerCard> Cards { get; private set; } = [];

        public Task<int> SaveCardsAsync(IReadOnlyCollection<CustomerCard> cards, CancellationToken cancellationToken = default)
        {
            Cards = cards;
            return Task.FromResult(cards.Count);
        }

        public Task<int> DeleteCardAsync(CustomerCard card) => throw new NotSupportedException();
        public Task<CustomerCard?> GetCardAsync(int id) => throw new NotSupportedException();
        public Task<List<CustomerCard>> GetCardsAsync(CardSortMode sortMode = CardSortMode.LastAccessed) => throw new NotSupportedException();
        public Task<int> SaveCardAsync(CustomerCard card) => throw new NotSupportedException();
        public Task<int> UpdateLastUsedAsync(int cardId) => throw new NotSupportedException();
    }

    private sealed class RecordingImportStore : ICardImportStore
    {
        public List<IReadOnlyCollection<CardShareData>> SavedBatches { get; } = [];

        public Task<int> SaveCardsAsync(
            IReadOnlyCollection<CardShareData> cards,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SavedBatches.Add(cards.ToArray());
            return Task.FromResult(cards.Count);
        }
    }
}
