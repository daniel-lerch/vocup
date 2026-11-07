using Avalonia;
using ReactiveUI.Avalonia;
using System;
using System.Threading;

namespace Vocup.Desktop;

class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        using SingleInstanceApp singleInstance = new("Vocup");
        if (singleInstance.IsPrimaryInstance)
        {
            BuildAvaloniaApp(singleInstance).StartWithClassicDesktopLifetime(args);
        }
        else
        {
            using CancellationTokenSource cts = new(TimeSpan.FromSeconds(5));
            singleInstance.NotifyPrimaryInstance(args, cts.Token).GetAwaiter().GetResult();
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp(SingleInstanceApp singleInstance)
        => AppBuilder.Configure(() => new App(singleInstance))
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace()
            .UseReactiveUI(rxuiBuilder => { });
}
