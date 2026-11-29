using System.Net;
using System.Text;
using System.Text.Json;
using AltKey.Services;

namespace AltKey.Tests.AiLocal;

public class LocalGgufBackendTests
{
    [Fact]
    public async Task SendChatCompletion_includesMaxTokens_and_returnsContent()
    {
        int port = SidecarProcessManager.FindFreePort(8090);
        var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();

        const string expectedContent = "안녕하세요";
        string? capturedBody = null;

        var serverTask = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                var ctx = await listener.GetContextAsync();
                using var reader = new StreamReader(ctx.Request.InputStream, Encoding.UTF8);
                capturedBody = await reader.ReadToEndAsync();
                var resp = new
                {
                    choices = new[] { new { message = new { role = "assistant", content = expectedContent } } }
                };
                var buf = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(resp));
                ctx.Response.StatusCode = 200;
                ctx.Response.ContentType = "application/json";
                await ctx.Response.OutputStream.WriteAsync(buf);
                ctx.Response.Close();
            }
        });

        try
        {
            string result = await LocalGgufBackend.SendChatCompletionAsync(
                $"http://127.0.0.1:{port}", "test input", "system prompt", CancellationToken.None);
            Assert.Equal(expectedContent, result);

            var req = JsonDocument.Parse(capturedBody!);
            Assert.Equal(4096, req.RootElement.GetProperty("max_tokens").GetInt32());
        }
        finally
        {
            listener.Stop();
        }
    }

    [Fact]
    public async Task SendChatCompletion_ContextOverflow_ThrowsKoreanMessage()
    {
        int port = SidecarProcessManager.FindFreePort(8091);
        var listener = new HttpListener();
        listener.Prefixes.Add($"http://127.0.0.1:{port}/");
        listener.Start();

        const string overflowBody = """{"error":{"code":400,"message":"request (15019 tokens) exceeds the available context size (8192 tokens), try increasing it","type":"exceed_context_size_error"}}""";

        var serverTask = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                var ctx = await listener.GetContextAsync();
                using var reader = new StreamReader(ctx.Request.InputStream, Encoding.UTF8);
                await reader.ReadToEndAsync();
                ctx.Response.StatusCode = 400;
                ctx.Response.ContentType = "application/json";
                var buf = Encoding.UTF8.GetBytes(overflowBody);
                await ctx.Response.OutputStream.WriteAsync(buf);
                ctx.Response.Close();
            }
        });

        try
        {
            var ex = await Assert.ThrowsAsync<AiServiceException>(() =>
                LocalGgufBackend.SendChatCompletionAsync($"http://127.0.0.1:{port}", "hi", "sys", CancellationToken.None));
            Assert.Contains("너무 길어", ex.Message);
        }
        finally
        {
            listener.Stop();
        }
    }


    private sealed class FakeSidecar : ISidecarProcess
    {
        public bool IsRunning { get; set; }
        public int StartCalls { get; private set; }
        public int DisposeCalls { get; private set; }

        public string BaseUrl => "http://127.0.0.1:9";

        public Task StartAsync(string enginePath, string modelPath, CancellationToken ct)
        {
            StartCalls++;
            IsRunning = true;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            DisposeCalls++;
            IsRunning = false;
            return ValueTask.CompletedTask;
        }
    }

    [Fact]
    public async Task UnloadAsync_StopsSidecar_And_FiresUnloaded()
    {
        var sidecar = new FakeSidecar { IsRunning = true };
        await using var backend = new LocalGgufBackend(sidecar, null!, null!);

        var unloadedFired = false;
        backend.Unloaded += () => unloadedFired = true;

        await backend.UnloadAsync();

        Assert.False(sidecar.IsRunning);
        Assert.Equal(1, sidecar.DisposeCalls);
        Assert.True(unloadedFired);
    }

    [Fact]
    public async Task UnloadAsync_WhenNotRunning_IsNoOp()
    {
        var sidecar = new FakeSidecar { IsRunning = false };
        await using var backend = new LocalGgufBackend(sidecar, null!, null!);

        await backend.UnloadAsync();

        Assert.Equal(0, sidecar.DisposeCalls);
    }

    [Fact]
    public async Task IdleTimeout_UnloadsSidecar()
    {
        var sidecar = new FakeSidecar { IsRunning = true };
        await using var backend = new LocalGgufBackend(sidecar, null!, null!, TimeSpan.FromMilliseconds(200));

        backend.RestartIdleTimer();

        await Task.Delay(600);

        Assert.False(sidecar.IsRunning);
        Assert.Equal(1, sidecar.DisposeCalls);
    }

    [Fact]
    public async Task NewRequest_CancelsIdleTimer()
    {
        var sidecar = new FakeSidecar { IsRunning = true };
        await using var backend = new LocalGgufBackend(sidecar, null!, null!, TimeSpan.FromMilliseconds(200));

        backend.RestartIdleTimer();
        await Task.Delay(100);
        backend.CancelIdleTimer();

        await Task.Delay(400);

        Assert.True(sidecar.IsRunning);
        Assert.Equal(0, sidecar.DisposeCalls);
    }

    [Fact]
    public async Task IdleZero_UnloadsImmediately()
    {
        var sidecar = new FakeSidecar { IsRunning = true };
        await using var backend = new LocalGgufBackend(sidecar, null!, null!, TimeSpan.Zero);

        backend.RestartIdleTimer();

        await Task.Delay(100);

        Assert.False(sidecar.IsRunning);
        Assert.Equal(1, sidecar.DisposeCalls);
    }

    [Fact]
    public void Dispose_Sync_StopsSidecar()
    {
        var sidecar = new FakeSidecar { IsRunning = true };
        var backend = new LocalGgufBackend(sidecar, null!, null!);

        backend.Dispose();

        Assert.False(sidecar.IsRunning);
        Assert.Equal(1, sidecar.DisposeCalls);
    }

    [Fact]
    public async Task Dispose_Twice_DisposesSidecarOnce()
    {
        var sidecar = new FakeSidecar { IsRunning = true };
        var backend = new LocalGgufBackend(sidecar, null!, null!);

        backend.Dispose();
        await backend.DisposeAsync();

        Assert.Equal(1, sidecar.DisposeCalls);
    }
}
