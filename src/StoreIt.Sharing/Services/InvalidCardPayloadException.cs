namespace StoreIt.Sharing.Services;

public sealed class InvalidCardPayloadException : Exception
{
    public InvalidCardPayloadException(string message, Exception? innerException = null,
        InvalidCardPayloadReason reason = InvalidCardPayloadReason.Unknown)
        : base(message, innerException)
    {
        Reason = reason;
    }

    public InvalidCardPayloadReason Reason { get; }
}
