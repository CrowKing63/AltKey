using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;

namespace AltKey.Services;

public interface ISidecarProcess
{
    bool IsRunning { get; }
    string BaseUrl { get; }
    Task StartAsync(string enginePath, string modelPath, CancellationToken ct);
    ValueTask DisposeAsync();
}

public class SidecarProcessManager : ISidecarProcess
{
    private Process? _process;
    private HttpClient? _healthClient;
    private int _port;
    private readonly SemaphoreSlim _startGate = new(1, 1);

    public bool IsRunning => _process is { HasExited: false };

    public string BaseUrl => $"http://127.0.0.1:{_port}";

    public static int FindFreePort(int startPort, int maxCandidates = 50)
    {
        for (int i = 0; i < maxCandidates; i++)
        {
            int port = startPort + i;
            try
            {
                var listener = new TcpListener(IPAddress.Loopback, port);
                listener.Start();
                listener.Stop();
                return port;
            }
            catch (SocketException)
            {
            }
        }
        throw new InvalidOperationException($"사용 가능한 포트를 찾지 못했습니다 (시작: {startPort}).");
    }

    public static string[] BuildStartArguments(string modelPath, int port)
    {
        return
        [
            "-m", modelPath,
            "--host", "127.0.0.1",
            "--port", port.ToString(),
            "--gpu-layers", "0",
            "-c", "8192",
            "--reasoning", "off",
            "--no-mmproj"
        ];
    }

    public async Task StartAsync(string enginePath, string modelPath, CancellationToken ct)
    {
        await _startGate.WaitAsync(ct);
        try
        {
            if (IsRunning)
                return;

            _port = FindFreePort(8080);

            var psi = new ProcessStartInfo
            {
                FileName = enginePath,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var a in BuildStartArguments(modelPath, _port))
                psi.ArgumentList.Add(a);

            _process = new Process { StartInfo = psi };
            _process.Start();

            try
            {
                await WaitForHealthyAsync(ct);
            }
            catch
            {
                await StopCoreAsync();
                throw;
            }
        }
        finally
        {
            _startGate.Release();
        }
    }

    private async Task WaitForHealthyAsync(CancellationToken ct)
    {
        _healthClient ??= new HttpClient();
        var deadline = DateTime.UtcNow.AddSeconds(120);
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var resp = await _healthClient.GetAsync($"{BaseUrl}/health", ct);
                if (resp.StatusCode == HttpStatusCode.OK)
                    return;
            }
            catch (HttpRequestException)
            {
            }
            await Task.Delay(500, ct);
        }
        throw new TimeoutException("llama-server가 준비되지 않았습니다 (health 타임아웃).");
    }

    public async Task StopAsync()
    {
        await _startGate.WaitAsync();
        try
        {
            await StopCoreAsync();
        }
        finally
        {
            _startGate.Release();
        }
    }

    private async Task StopCoreAsync()
    {
        var proc = _process;
        _process = null;
        if (proc is { HasExited: false })
        {
            try
            {
                proc.Kill(entireProcessTree: true);
                await proc.WaitForExitAsync();
            }
            catch
            {
            }
        }
        proc?.Dispose();
        _healthClient?.Dispose();
        _healthClient = null;
    }

    public async ValueTask DisposeAsync() => await StopAsync();
}
