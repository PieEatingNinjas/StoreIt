namespace StoreIt.Sharing.Services;

public enum InvalidCardPayloadReason
{
    Unknown,
    TooMuchData,
    TooLarge,
    InvalidCard,
    IncompleteBarcode,
    InvalidBarcode,
    InvalidCodeCount
}
