namespace StoreIt.Core.WhatsNew;

public interface IWhatsNewService
{
    Task ShowLatestWhatsNewAsync(bool bypassCheck = false);
}