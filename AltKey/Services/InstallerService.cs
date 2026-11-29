using System.Diagnostics;
using System.IO;

namespace AltKey.Services;

public class InstallerService
{
    public async Task<int> RunInstallerAsync(
        string installerPath,
        bool autoRestart = false,
        bool requestElevation = true)
    {
        if (!File.Exists(installerPath))
            throw new FileNotFoundException($"Installer not found: {installerPath}");

        var psi = new ProcessStartInfo
        {
            FileName = installerPath,
            Arguments = GetArguments(autoRestart),
            UseShellExecute = true
        };

        if (requestElevation)
            psi.Verb = "runas";

        using var process = Process.Start(psi);
        if (process == null) return -1;

        await process.WaitForExitAsync();
        var exitCode = process.ExitCode;

        try { File.Delete(installerPath); }
        catch {  }

        return exitCode;
    }

    public void StartInstaller(
        string installerPath,
        bool autoRestart = true,
        bool requestElevation = true)
    {
        if (!File.Exists(installerPath))
            throw new FileNotFoundException($"Installer not found: {installerPath}");

        var psi = new ProcessStartInfo
        {
            FileName = installerPath,
            Arguments = GetArguments(autoRestart),
            UseShellExecute = true
        };

        if (requestElevation)
            psi.Verb = "runas";

        Process.Start(psi);
    }

    private string GetArguments(bool autoRestart)
    {
        return autoRestart
            ? "/VERYSILENT /SUPPRESSMSGBOXES /CLOSEAPPLICATIONS /AUTORESTART /LOG"
            : "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS";
    }
}
