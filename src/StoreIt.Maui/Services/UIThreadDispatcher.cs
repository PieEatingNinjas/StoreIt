using StoreIt.Core.Misc;
using StoreIt.Maui;

namespace StoreIt.Services;
public class UIThreadDispatcher : IUIThreadDispatcher
{
    public Task InvokeAsync(Func<Task> action)
    {
        return App.Current!.Dispatcher.DispatchAsync(action);
    }
}