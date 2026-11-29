using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Windows;
using AltKey.Services;
using AltKey.ViewModels;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;

namespace AltKey.Tools;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    private DispatcherTimer? _watchdogTimer;

    private IntPtr _mainAppHandle;

    private const uint StillActive = 259;

    private int _mainAppPid;

    private const int MaxOpenProcessRetries = 15;
    private int _openProcessRetries;

    private Mutex? _instanceMutex;

    public App()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnCurrentDomainUnhandledException;
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            base.OnStartup(e);

            var rawArgs = e.Args ?? Array.Empty<string>();
            var isResident = rawArgs.Contains("--resident", StringComparer.OrdinalIgnoreCase);
            var mainPidArg = GetArgumentValue(rawArgs, "--main-pid");

            _instanceMutex = new Mutex(
                initiallyOwned: true,
                name: "AltKey.Tools_SingleInstance_Mutex",
                out var createdNew);
            if (!createdNew)
            {
                if (ForwardToExistingInstance(rawArgs, isResident))
                {
                    Shutdown();
                    return;
                }
            }

            PathResolver.OverrideDataDir(GetDataDirArgument(rawArgs));

            var services = new ServiceCollection();

            services.AddSingleton<ConfigService>();
            services.AddSingleton<ThemeService>();
            services.AddSingleton<LayoutService>();
            services.AddSingleton<ILayoutRepository, LayoutRepository>();
            services.AddSingleton<LayoutEditorViewModel>();

            services.AddSingleton<Func<string, WordFrequencyStore>>(_ => lang => new WordFrequencyStore(lang));
            services.AddSingleton<Func<string, BigramFrequencyStore>>(_ => lang => new BigramFrequencyStore(lang));
            services.AddSingleton<KoreanDictionary>();
            services.AddSingleton<EnglishDictionary>();
            services.AddSingleton<IUserDictionaryRepository, UserDictionaryRepository>();
            services.AddSingleton<UserDictionaryEditorViewModel>();

            Services = services.BuildServiceProvider();
            ApplyInitialTheme();
            ApplyScaledFontSizes();

            if (isResident)
            {
                ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;
                StartIpcServer();
                StartMainAppWatchdog(mainPidArg);
                return;
            }

            var toolName = GetToolArgument(rawArgs);
            if (!string.IsNullOrWhiteSpace(toolName))
            {
                var window = ToolWindowRegistry.GetOrCreate(
                    toolName,
                    BuildHeaderShortcutExtraArgs(rawArgs, toolName));
                MainWindow = window;
                window.Show();
                window.Activate();
                StartMainAppWatchdog(mainPidArg);
                return;
            }

            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
            StartMainAppWatchdog(mainPidArg);
        }
        catch (Exception ex)
        {
            ShowFatalStartupError(ex);
            Shutdown(-1);
        }
    }

    private static bool ForwardToExistingInstance(string[] args, bool isResident)
    {
        if (isResident)
        {
            return true;
        }

        var toolName = GetToolArgument(args);
        string message;
        if (!string.IsNullOrWhiteSpace(toolName))
        {
            var extraArgs = BuildHeaderShortcutExtraArgs(args, toolName);
            message = extraArgs is null ? $"open {toolName}" : $"open {toolName} {extraArgs}";
        }
        else
        {
            message = "open hub";
        }

        for (var attempt = 0; attempt < 4; attempt++)
        {
            if (ToolsIpc.TrySend(message, timeoutMs: 400))
            {
                return true;
            }

            Thread.Sleep(300);
        }

        return false;
    }

    private static string? BuildHeaderShortcutExtraArgs(string[] args, string toolName)
    {
        if (!string.Equals(toolName, "header-shortcut", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var buttonId = GetArgumentValue(args, "--header-button-id");
        var mode = GetArgumentValue(args, "--header-button-mode");
        if (buttonId is null && mode is null)
        {
            return null;
        }

        var parts = new List<string>();
        if (buttonId is not null) parts.Add($"--header-button-id {buttonId}");
        if (mode is not null) parts.Add($"--header-button-mode {mode}");
        return string.Join(" ", parts);
    }

    private void StartIpcServer()
    {
        var thread = new Thread(() =>
        {
            while (true)
            {
                NamedPipeServerStream? server = null;
                try
                {
                    server = ToolsIpc.CreateServer();
                    server.WaitForConnection();

                    using var reader = new System.IO.StreamReader(server);
                    var line = reader.ReadLine();
                    if (line is null)
                    {
                        continue;
                    }

                    Dispatcher.Invoke(() => HandleIpcMessage(line));
                }
                catch (Exception ex) when (!(Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished))
                {
                    LogIpcError(ex);
                }
                finally
                {
                    server?.Dispose();
                }

                if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
                {
                    break;
                }
            }
        })
        { IsBackground = true };
        thread.Start();
    }

    private static void LogIpcError(Exception ex)
    {
        try
        {
            File.AppendAllText(
                Path.Combine(PathResolver.DataDir, "tools-ipc.log"),
                $"[{DateTime.Now:u}] {ex}\n\n");
        }
        catch
        {
        }
    }

    private void HandleIpcMessage(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.Length == 0)
        {
            return;
        }

        var separatorIndex = trimmed.IndexOf(' ');
        var command = separatorIndex < 0 ? trimmed : trimmed.Substring(0, separatorIndex);
        var payload = separatorIndex < 0 ? null : trimmed.Substring(separatorIndex + 1).Trim();

        switch (command.ToLowerInvariant())
        {
            case "exit":
                Shutdown();
                break;

            case "font-scale":
                if (int.TryParse(payload, out var fontScalePercent))
                {
                    ApplyScaledFontSizes(fontScalePercent);
                }

                break;

            case "open" when string.Equals(payload, "hub", StringComparison.OrdinalIgnoreCase):
                ShowHubWindow();
                break;

            case "open":
                if (string.IsNullOrWhiteSpace(payload))
                {
                    return;
                }

                var toolParts = payload.Split(' ', 2);
                try
                {
                    var window = ToolWindowRegistry.GetOrCreate(
                        toolParts[0],
                        toolParts.Length > 1 ? toolParts[1] : null);
                    window.Show();
                    window.Activate();
                }
                catch (ArgumentException)
                {
                }

                break;
        }
    }

    private void ShowHubWindow()
    {
        if (MainWindow is MainWindow { IsLoaded: true })
        {
            MainWindow.Activate();
            return;
        }

        var hub = new MainWindow();
        MainWindow = hub;
        hub.Show();
    }

    private void StartMainAppWatchdog(string? mainPidText)
    {
        if (!int.TryParse(mainPidText, out _mainAppPid))
        {
            return;
        }
        _openProcessRetries = 0;

        _mainAppHandle = OpenProcess(0x1000, inheritHandle: false, _mainAppPid);

        _watchdogTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(2),
        };
        _watchdogTimer.Tick += (_, _) => CheckMainAppAlive();
        _watchdogTimer.Start();
    }

    private void CheckMainAppAlive()
    {
        if (_mainAppHandle == IntPtr.Zero)
        {
            _mainAppHandle = OpenProcess(0x1000, inheritHandle: false, _mainAppPid);
            if (_mainAppHandle == IntPtr.Zero)
            {
                if (++_openProcessRetries >= MaxOpenProcessRetries)
                    Shutdown();
                return;
            }
            _openProcessRetries = 0;
        }

        if (GetExitCodeProcess(_mainAppHandle, out var exitCode) && exitCode != StillActive)
            Shutdown();
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetExitCodeProcess(IntPtr hProcess, out uint lpExitCode);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr hObject);

    private static void ApplyInitialTheme()
    {
        var configService = Services.GetRequiredService<ConfigService>();
        var themeService = Services.GetRequiredService<ThemeService>();
        themeService.Apply(configService.Current.Theme);
    }

    private static void ApplyScaledFontSizes(int? scalePercent = null)
    {
        var configService = Services.GetRequiredService<ConfigService>();
        var percent = scalePercent ?? configService.Current.KeyFontScalePercent;
        percent = Math.Clamp(percent, 80, 220);

        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        app.Resources["ScaledSettingsSubFontSize"] = 11.0 * percent / 100.0;
        app.Resources["ScaledSettingsBaseFontSize"] = 12.0 * percent / 100.0;
        app.Resources["ScaledSettingsBodyLargeFontSize"] = 14.0 * percent / 100.0;
        app.Resources["ScaledSettingsHeadingFontSize"] = 16.0 * percent / 100.0;
        app.Resources["ScaledToolTitleFontSize"] = 22.0 * percent / 100.0;
    }

    private static string? GetToolArgument(string[] args)
    {
        if (args is null || args.Length == 0)
        {
            return null;
        }

        for (var i = 0; i < args.Length; i++)
        {
            if (!string.Equals(args[i], "--tool", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (i + 1 < args.Length)
            {
                return args[i + 1];
            }
        }

        return null;
    }

    private static string? GetDataDirArgument(string[] args)
    {
        return GetArgumentValue(args, "--data-dir");
    }

    private static string? GetArgumentValue(string[] args, string optionName)
    {
        if (args is null || args.Length == 0)
        {
            return null;
        }

        for (var i = 0; i < args.Length; i++)
        {
            if (!string.Equals(args[i], optionName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (i + 1 < args.Length)
            {
                return args[i + 1];
            }
        }

        return null;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Services.GetService<IUserDictionaryRepository>()?.Flush();

        _watchdogTimer?.Stop();
        _watchdogTimer = null;

        if (_mainAppHandle != IntPtr.Zero)
        {
            CloseHandle(_mainAppHandle);
            _mainAppHandle = IntPtr.Zero;
        }

        _instanceMutex?.Dispose();
        _instanceMutex = null;

        if (Services is IDisposable disposable)
        {
            disposable.Dispose();
        }

        base.OnExit(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ShowFatalStartupError(e.Exception);
        e.Handled = true;
        Shutdown(-1);
    }

    private void OnCurrentDomainUnhandledException(object? sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            ShowFatalStartupError(ex);
        }
    }

    private static void ShowFatalStartupError(Exception ex)
    {
        MessageBox.Show(
            "AltKey.Tools를 여는 중 오류가 발생했습니다.\n\n" + ex,
            "AltKey.Tools 실행 오류",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
