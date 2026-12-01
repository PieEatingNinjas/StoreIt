using StoreIt.Core.Misc;

namespace StoreIt.Core.Tests.Support;

internal sealed class FakeUIThreadDispatcher : IUIThreadDispatcher
{
    public int InvocationCount { get; private set; }
    public Task PendingAction { get; private set; } = Task.CompletedTask;

    public Task InvokeAsync(Func<Task> action)
    {
        InvocationCount++;
        PendingAction = action();
        return PendingAction;
    }
}
