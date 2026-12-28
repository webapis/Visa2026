using System;
using System.Threading;
using DevExpress.Persistent.Base;

#nullable enable

namespace Visa2026.Module.Services.ApplicationWorkspace;

/// <summary>
/// Runs a view's reaction to a process-wide event on the circuit that owns the view.
/// The publisher is often another officer. Touching the view's ObjectSpace on the publisher's
/// thread overlaps the owner's own queries ("A second operation was started on this context
/// instance") and throws into the publisher's save.
/// </summary>
public sealed class OwnerCircuitDispatcher
{
    private SynchronizationContext? _circuit;
    private ExecutionContext? _executionContext;

    /// <summary>Call from the owning view's activation, on its circuit.</summary>
    public void Attach()
    {
        _circuit = SynchronizationContext.Current;
        _executionContext = ExecutionContext.Capture();
    }

    /// <summary>Drops work that is queued but has not run yet.</summary>
    public void Detach()
    {
        _circuit = null;
        _executionContext = null;
    }

    /// <summary>
    /// Queues <paramref name="action"/> on the owning circuit and returns at once.
    /// Never throws to the caller. Without a circuit there is no safe thread, so the action is
    /// skipped; the list still reloads when its tab gets focus.
    /// </summary>
    public void Post(Action action)
    {
        var circuit = _circuit;
        if (circuit == null)
            return;

        void Queue() => circuit.Post(_ => Run(circuit, action), null);

        // Post carries the caller's AsyncLocals (user, culture). Use the owner's instead.
        var executionContext = _executionContext;
        if (executionContext == null)
            Queue();
        else
            ExecutionContext.Run(executionContext, _ => Queue(), null);
    }

    private void Run(SynchronizationContext circuit, Action action)
    {
        if (!ReferenceEquals(_circuit, circuit))
            return;

        try
        {
            action();
        }
        catch (Exception ex)
        {
            // An unhandled exception here would end the owner's circuit over a list repaint.
            Tracing.Tracer.LogError($"List refresh after a case change failed: {ex}");
        }
    }
}
