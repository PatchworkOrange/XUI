using System.Collections.Concurrent;

namespace XUI.Pdf;

internal static class PdfWorker
{
    private static readonly BlockingCollection<Action> s_queue;

    private static readonly Thread s_thread;

    static PdfWorker()
    {
        s_queue = new BlockingCollection<Action>();
        s_thread = new Thread(() =>
        {
            PdfInterop.RoInitialize(1);
            foreach (Action item in s_queue.GetConsumingEnumerable())
            {
                item();
            }
        })
        {
            IsBackground = true,
            Name = "XUI PDF"
        };
        s_thread.SetApartmentState(ApartmentState.MTA);
        s_thread.Start();
    }

    public static Task<T> Run<T>(Func<T> work, CancellationToken cancel = default(CancellationToken))
    {
        TaskCompletionSource<T> tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        s_queue.Add(() =>
        {
            if (cancel.IsCancellationRequested)
            {
                tcs.TrySetCanceled(cancel);
                return;
            }

            try
            {
                tcs.TrySetResult(work());
            }
            catch (OperationCanceledException)
            {
                tcs.TrySetCanceled(cancel);
            }
            catch (Exception exception)
            {
                tcs.TrySetException(exception);
            }
        });
        return tcs.Task;
    }
}
