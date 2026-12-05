using FluentAssertions;
using Microsoft.Maui.Controls;
using StoreIt.Maui.Views;
using Xunit;

namespace StoreIt.Maui.Tests;

public sealed class ViewCardPageLayoutTests
{
    [Theory]
    [InlineData(260, 140, 1, 1, 0)]
    [InlineData(290, 140, 2, 0, 1)]
    [InlineData(320, 180, 1, 1, 0)]
    public void UpdateCardActionLayout_AvailableSpace_PlacesButtonsWithoutClipping(
        double availableWidth, double buttonWidth, int columns, int shareRow, int shareColumn)
    {
        var edit = new Button();
        var share = new Button();
        var actions = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star)],
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)],
            ColumnSpacing = 10,
            Children = { edit, share }
        };
        Grid.SetRow(share, 1);

        ViewCardPage.UpdateCardActionLayout(actions, share, availableWidth, buttonWidth);

        actions.ColumnDefinitions.Should().HaveCount(columns);
        Grid.GetRow(share).Should().Be(shareRow);
        Grid.GetColumn(share).Should().Be(shareColumn);
        actions.Children.Should().Equal(edit, share);
    }

    [Fact]
    public void UpdateCardActionLayout_WidthChanges_RestoresStackedLayout()
    {
        var share = new Button();
        var actions = new Grid
        {
            ColumnDefinitions = [new(GridLength.Star)],
            RowDefinitions = [new(GridLength.Auto), new(GridLength.Auto)],
            ColumnSpacing = 10
        };

        ViewCardPage.UpdateCardActionLayout(actions, share, 320, 140);
        ViewCardPage.UpdateCardActionLayout(actions, share, 260, 140);

        actions.ColumnDefinitions.Should().ContainSingle();
        actions.RowDefinitions.Should().HaveCount(2);
        Grid.GetRow(share).Should().Be(1);
        Grid.GetColumn(share).Should().Be(0);
    }
}
