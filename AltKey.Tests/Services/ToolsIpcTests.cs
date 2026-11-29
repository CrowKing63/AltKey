using System.Diagnostics;
using AltKey.Services;

namespace AltKey.Tests.Services;

public class ToolsIpcTests
{
    private static string CreateTestPipeName() =>
        "AltKey.Tests.Ipc." + Guid.NewGuid().ToString("N");

    [Fact]
    public void TrySend_ReturnsFalse_WhenNoServerListening()
    {
        var pipeName = CreateTestPipeName();
        var stopwatch = Stopwatch.StartNew();
        var sent = ToolsIpc.TrySend("open layout", pipeName, timeoutMs: 300);
        stopwatch.Stop();

        Assert.False(sent);
        Assert.True(stopwatch.ElapsedMilliseconds < 2500,
            $"TrySend가 {stopwatch.ElapsedMilliseconds}ms 동안 막혀 있었습니다.");
    }

    [Fact]
    public void TrySend_DeliversMessage_WhenServerListening()
    {
        var pipeName = CreateTestPipeName();
        string? received = null;
        using var server = ToolsIpc.CreateServer(pipeName);
        var thread = new Thread(() =>
        {
            server.WaitForConnection();
            using var reader = new System.IO.StreamReader(server);
            received = reader.ReadLine();
        })
        { IsBackground = true };
        thread.Start();

        var sent = false;
        for (var attempt = 0; attempt < 10 && !sent; attempt++)
        {
            sent = ToolsIpc.TrySend("open layout", pipeName, timeoutMs: 500);
            if (!sent)
            {
                Thread.Sleep(100);
            }
        }

        Assert.True(sent, "서버가 듣고 있음에도 TrySend가 실패했습니다.");
        thread.Join(2000);
        Assert.Equal("open layout", received);
    }

    [Fact]
    public void SanitizePipeName_KeepsOnlyAllowedCharacters()
    {
        Assert.Equal("user_name", ToolsIpc.SanitizePipeName("user@name"));
        Assert.Equal("a.b_c", ToolsIpc.SanitizePipeName("a.b_c"));
    }
}
