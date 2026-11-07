using Avalonia.Controls.ApplicationLifetimes;
using System;
using System.Net.Sockets;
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

            ListenForSecondaryInstances(desktop, mainViewModel);
        }

        base.OnFrameworkInitializationCompleted();
    }

    private async void ListenForSecondaryInstances(IClassicDesktopStyleApplicationLifetime desktop, MainViewModel mainViewModel)
    {
        CancellationTokenSource stoppingSource = new();

        desktop.Exit += (_, _) =>
        {
            stoppingSource.Cancel();
            stoppingSource.Dispose();
        };

        try
        {
            await singleInstance.Listen(request =>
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
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            // TODO: Show a status message that tells the user to delete /tmp/CoreFxPipe_<pipeName> and restart the application
        }
        catch (Exception)
        {
            // TODO: Show generic exception status message
        }
    }
}
