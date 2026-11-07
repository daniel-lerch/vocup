using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Vocup.Desktop;

public class SingleInstanceApp : IDisposable
{
    private readonly Mutex mutex;

    public SingleInstanceApp(string appName)
    {
        if (OperatingSystem.IsWindows())
            PipeName = appName;
        else
            PipeName = $"{appName}_{Environment.UserName}";

        NamedWaitHandleOptions options = new() { CurrentUserOnly = true };
        mutex = new Mutex(initiallyOwned: false, appName, options);
        try
        {
            IsPrimaryInstance = mutex.WaitOne(TimeSpan.Zero);
        }
        catch (AbandonedMutexException)
        {
            IsPrimaryInstance = true;
        }
    }

    public void Dispose()
    {
        if (IsPrimaryInstance)
            mutex.ReleaseMutex();
        mutex.Dispose();
    }

    public bool IsPrimaryInstance { get; private set; }
    public string PipeName { get; }

    public async Task Listen(Action<LaunchRequest> handleRequest, CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // .NET 10 Creates a UNIX domain socket at /tmp/CoreFxPipe_<pipeName> on Linux
                // It silently steals the socket from other processes but if it cannot delete the socket, it throws a SocketException with AddressAlreadyInUse
                NamedPipeServerStream pipe = new(PipeName, PipeDirection.In, NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await pipe.WaitForConnectionAsync(stoppingToken).ConfigureAwait(false);

                HandleConnection(pipe, handleRequest, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private static async void HandleConnection(NamedPipeServerStream pipe, Action<LaunchRequest> handleRequest, CancellationToken stoppingToken)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            cts.CancelAfter(TimeSpan.FromSeconds(5));

            byte[] lengthBuffer = new byte[4];
            await pipe.ReadExactlyAsync(lengthBuffer, cts.Token).ConfigureAwait(false);
            uint length = BitConverter.ToUInt32(lengthBuffer);
            byte[] buffer = new byte[length];
            int read = await pipe.ReadAsync(buffer, cts.Token).ConfigureAwait(false);
            LaunchRequest? launchRequest = JsonSerializer.Deserialize(buffer, LaunchRequestContext.Default.LaunchRequest);
            if (launchRequest == null)
                Debug.WriteLine("Failed to deserialize launch request");
            else
                handleRequest(launchRequest);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Ignore cancellation due to stopping the listener
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Failed to handle pipe connection: {0}", ex.Message);
        }
        finally
        {
            pipe.Dispose();
        }
    }

    public async Task NotifyPrimaryInstance(string[] args, CancellationToken cancellationToken)
    {
        using NamedPipeClientStream pipe = new(".", PipeName, PipeDirection.Out, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await pipe.ConnectAsync(cancellationToken).ConfigureAwait(false);
        if (OperatingSystem.IsWindowsVersionAtLeast(6, 0, 6000))
        {
            Windows.Win32.PInvoke.GetNamedPipeServerProcessId(pipe.SafePipeHandle, out uint serverProcessId);
            Windows.Win32.PInvoke.AllowSetForegroundWindow(serverProcessId);
        }
        LaunchRequest launchRequest = new(args, Environment.GetEnvironmentVariable("XDG_ACTIVATION_TOKEN"));
        MemoryStream jsonStream = new();
        JsonSerializer.Serialize(jsonStream, launchRequest, LaunchRequestContext.Default.LaunchRequest);
        byte[] lengthBuffer = BitConverter.GetBytes((uint)jsonStream.Length);
        await pipe.WriteAsync(lengthBuffer, cancellationToken).ConfigureAwait(false);
        jsonStream.Seek(0, SeekOrigin.Begin);
        await jsonStream.CopyToAsync(pipe, cancellationToken).ConfigureAwait(false);
        await pipe.FlushAsync(cancellationToken).ConfigureAwait(false);
    }
}
