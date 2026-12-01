
namespace StoreIt.Core.Misc;

public interface IUIThreadDispatcher
{
    Task InvokeAsync(Func<Task> action);
}
