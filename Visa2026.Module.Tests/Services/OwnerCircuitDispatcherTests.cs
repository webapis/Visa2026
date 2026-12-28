using System;
using System.Collections.Generic;
using System.Threading;
using Visa2026.Module.Services.ApplicationWorkspace;
using Xunit;

namespace Visa2026.Module.Tests.Services;

public class OwnerCircuitDispatcherTests
{
    private static readonly AsyncLocal<string> CurrentUser = new();

    [Fact]
    public void ProgressNotification_DoesNotRunListRefreshOnThePublisher()
    {
        var circuit = new QueuedCircuit();
        var dispatcher = AttachOn(circuit, "list owner");
        var refreshes = 0;
        void Handler(Guid _) => dispatcher.Post(() =>
        {
            refreshes++;
            throw new InvalidOperationException("A second operation was started on this context instance");
        });

        var instanceId = Guid.NewGuid();
        ApplicationProfileInstanceListDisplayHub.ProgressChanged += Handler;
        try
        {
            ApplicationProfileInstanceListDisplayHub.NotifyProgressChanged(instanceId);
            Assert.Equal(0, refreshes);

            circuit.RunQueued();
            Assert.Equal(1, refreshes);
        }
        finally
        {
            ApplicationProfileInstanceListDisplayHub.ProgressChanged -= Handler;
            ApplicationProfileInstanceListDisplayHub.ClearPendingProgress(instanceId);
        }
    }

    [Fact]
    public void Post_RunsWithTheOwnersContext_NotThePublishers()
    {
        var circuit = new QueuedCircuit();
        var dispatcher = AttachOn(circuit, "list owner");
        string? seen = null;

        CurrentUser.Value = "advancing officer";
        dispatcher.Post(() => seen = CurrentUser.Value);
        circuit.RunQueued();

        Assert.Equal("list owner", seen);
        Assert.Equal("advancing officer", CurrentUser.Value);
    }

    [Fact]
    public void Detach_DropsQueuedWork()
    {
        var circuit = new QueuedCircuit();
        var dispatcher = AttachOn(circuit, "list owner");
        var ran = false;

        dispatcher.Post(() => ran = true);
        dispatcher.Detach();
        circuit.RunQueued();

        Assert.False(ran);
    }

    private static OwnerCircuitDispatcher AttachOn(SynchronizationContext circuit, string user)
    {
        var dispatcher = new OwnerCircuitDispatcher();
        var previousContext = SynchronizationContext.Current;
        var previousUser = CurrentUser.Value;
        SynchronizationContext.SetSynchronizationContext(circuit);
        CurrentUser.Value = user;
        try
        {
            dispatcher.Attach();
        }
        finally
        {
            CurrentUser.Value = previousUser!;
            SynchronizationContext.SetSynchronizationContext(previousContext);
        }

        return dispatcher;
    }

    /// <summary>Queues posts with the poster's ExecutionContext, as Blazor's circuit does.</summary>
    private sealed class QueuedCircuit : SynchronizationContext
    {
        private readonly Queue<(SendOrPostCallback Callback, object? State, ExecutionContext Context)> _queue = new();

        public override void Post(SendOrPostCallback d, object? state) =>
            _queue.Enqueue((d, state, ExecutionContext.Capture()!));

        public void RunQueued()
        {
            while (_queue.TryDequeue(out var item))
                ExecutionContext.Run(item.Context, _ => item.Callback(item.State), null);
        }
    }
}
