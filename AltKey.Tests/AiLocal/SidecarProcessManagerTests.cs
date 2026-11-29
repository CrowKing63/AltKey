using System.Net;
using System.Net.Sockets;
using AltKey.Services;

namespace AltKey.Tests.AiLocal;

public class SidecarProcessManagerTests
{
    [Fact]
    public void FindFreePort_returnsStartPort_whenFree()
    {
        int port = GetAnOpenPort();
        Assert.Equal(port, SidecarProcessManager.FindFreePort(port));
    }

    [Fact]
    public void FindFreePort_skipsOccupiedPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, GetAnOpenPort());
        listener.Start();
        int occupied = (listener.Server.LocalEndPoint as IPEndPoint)!.Port;

        try
        {
            int result = SidecarProcessManager.FindFreePort(occupied);
            Assert.NotEqual(occupied, result);
        }
        finally
        {
            listener.Stop();
        }
    }

    [Fact]
    public void BuildStartArguments_includesModel_port_and_gpuDisabled()
    {
        var args = SidecarProcessManager.BuildStartArguments(@"C:\models\EXAONE.gguf", 8096);

        int mIdx = Array.IndexOf(args, "-m");
        Assert.True(mIdx >= 0);
        Assert.Equal(@"C:\models\EXAONE.gguf", args[mIdx + 1]);

        int pIdx = Array.IndexOf(args, "--port");
        Assert.True(pIdx >= 0);
        Assert.Equal("8096", args[pIdx + 1]);

        int gIdx = Array.IndexOf(args, "--gpu-layers");
        Assert.True(gIdx >= 0);
        Assert.Equal("0", args[gIdx + 1]);

        int cIdx = Array.IndexOf(args, "-c");
        Assert.True(cIdx >= 0);
        Assert.Equal("8192", args[cIdx + 1]);

        int rIdx = Array.IndexOf(args, "--reasoning");
        Assert.True(rIdx >= 0);
        Assert.Equal("off", args[rIdx + 1]);

        int vIdx = Array.IndexOf(args, "--no-mmproj");
        Assert.True(vIdx >= 0);
    }

    private static int GetAnOpenPort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        int p = (l.Server.LocalEndPoint as IPEndPoint)!.Port;
        l.Stop();
        return p;
    }
}
