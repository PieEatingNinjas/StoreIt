using CommunityToolkit.Mvvm.ComponentModel;

namespace StoreIt.Core.Models;

public partial class CardColor : ObservableObject
{
    [ObservableProperty]
    private string name = string.Empty;
    public string Value { get; set; } = string.Empty;

    [ObservableProperty]
    private bool isSelected;
}
