namespace StoreIt.Core.Navigation;

public interface INavigationService
{
    Task NavigateTo(string route, Dictionary<string, object>? parameters = null);
    Task GoBack();
    Task GoBack(Dictionary<string, object> parameters);
}