using FluentAssertions;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using StoreIt.Core.Models;
using StoreIt.Core.Persistence;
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
        await new CardShareService(serializer, share, resources).ShareAsync(card);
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
