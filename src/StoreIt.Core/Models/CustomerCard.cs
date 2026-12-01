
using ZXing;

namespace StoreIt.Core.Models;

public class CustomerCard
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? BarcodeData { get; set; }

    public BarcodeFormat? BarcodeFormat { get; set; }

    public DateTime DateAdded { get; set; }

    public DateTime LastUsed { get; set; }

    public string? Color { get; set; }

    public bool IsFavorite { get; set; }

    public bool IsPrivate { get; set; }

    public string? CustomCode { get; set; }

    public bool HasBarcode => !string.IsNullOrEmpty(BarcodeData);

    public bool HasCustomCode => !string.IsNullOrEmpty(CustomCode);
}