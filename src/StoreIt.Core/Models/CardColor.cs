using CommunityToolkit.Mvvm.ComponentModel;

namespace StoreIt.Core.Models;

public partial class CardColor : ObservableObject
{
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;

    [ObservableProperty]
    private bool isSelected;
}
