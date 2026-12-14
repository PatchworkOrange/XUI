using System.ComponentModel;

namespace XUI.Net;

public abstract class XSocketBase : IDisposable
{
    public ISynchronizeInvoke? SynchronizingObject
 { get; set; }

    public event EventHandler<XSocketErrorEventArgs>? ErrorOccurred;

    private protected void Marshal(Action action)
    {
        ISynchronizeInvoke synchronizingObject = SynchronizingObject;
        if (synchronizingObject != null && synchronizingObject.InvokeRequired)
        {
            synchronizingObject.BeginInvoke(action, null);
        }
        else
        {
            action();
        }
    }

    private protected void RaiseError(Exception ex)
    {
        Marshal(() =>
        {
            ErrorOccurred?.Invoke(this, new XSocketErrorEventArgs(ex));
        });
    }

    public abstract void Dispose();
}
