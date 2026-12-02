using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;

namespace ReportEngine.App.AppHelpers;

public static class BackgroundExecutor
{
    public static async Task ExecuteAsync(Action backgroundWork)
    {
        try
        {
            await Task.Run(backgroundWork);
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            throw;
        }
    }
    
    public static Task<T> RunAsync<T>(
        Func<T> action,
        CancellationToken cancellationToken = default)
    {
        return Application.Current.Dispatcher
            .InvokeAsync(action, DispatcherPriority.Normal, cancellationToken)
            .Task;
    }
}