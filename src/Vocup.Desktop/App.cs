using Avalonia.Controls.ApplicationLifetimes;
using System;
using System.Threading;
using Vocup.ViewModels;
using Vocup.Views;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Vocup.Desktop;

public class App : Vocup.App
{
    private readonly SingleInstanceApp singleInstance;

    public App(SingleInstanceApp singleInstance)
    {
        this.singleInstance = singleInstance;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            MainViewModel mainViewModel = new MainViewModel();

            desktop.MainWindow = new MainWindow
            {
                DataContext = mainViewModel,
            };

            CancellationTokenSource stoppingSource = new();

            desktop.Exit += (_, _) =>
            {
                stoppingSource.Cancel();
                stoppingSource.Dispose();
            };

            _ = singleInstance.Listen(request =>
            {
                if (request.Args.Length > 0)
                {
                    mainViewModel.OpenFile(request.Args[0], desktop.MainWindow.StorageProvider);

                    if (OperatingSystem.IsWindowsVersionAtLeast(5))
                    {
                        if (desktop.MainWindow.TryGetPlatformHandle()?.Handle is { } hWnd)
                        {
                            PInvoke.SetForegroundWindow((HWND)hWnd);
                        }
                    }
                }
            }, stoppingSource.Token);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
