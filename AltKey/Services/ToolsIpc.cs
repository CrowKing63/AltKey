using System.IO;
using System.IO.Pipes;

namespace AltKey.Services;

public static class ToolsIpc
{
    public static string PipeName => "AltKey.Tools.Ipc." + SanitizePipeName(Environment.UserName);

    internal static string SanitizePipeName(string raw) =>
        new(raw.Select(c => char.IsLetterOrDigit(c) || c is '_' or '.' ? c : '_').ToArray());

    public static bool TrySend(string message, int timeoutMs = 800) =>
        TrySend(message, PipeName, timeoutMs);

    public static bool TrySend(string message, string pipeName, int timeoutMs)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", pipeName);
            client.Connect(timeoutMs);
            using var writer = new StreamWriter(client) { AutoFlush = true };
            writer.WriteLine(message);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static NamedPipeServerStream CreateServer() => CreateServer(PipeName);

    public static NamedPipeServerStream CreateServer(string pipeName) =>
        new(pipeName, PipeDirection.InOut);
}
