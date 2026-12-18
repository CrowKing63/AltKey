using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using AltKey.Services;
using AltKey.Services.InputLanguage;
using AltKey.ViewModels;
using AltKey.Models;

namespace AltKey;

public partial class App : System.Windows.Application
{
    public static IServiceProvider Services { get; private set; } = null!;
    
    private ConfigService? _configService;

    private static readonly long _startTick = Environment.TickCount64;

    private static Mutex? _instanceMutex;

    private static EventWaitHandle? _restoreWindowEvent;

    private static RegisteredWaitHandle? _restoreWindowWaitHandle;

    protected override void OnStartup(StartupEventArgs e)
    {
        const string mutexName = "AltKey_SingleInstance_Mutex";
        _instanceMutex = new Mutex(initiallyOwned: true, name: mutexName, out bool createdNew);
        if (!createdNew)
        {
            SignalExistingInstanceToRestore();
            _instanceMutex.Dispose();
            _instanceMutex = null;
            Shutdown();
            return;
        }

        _restoreWindowEvent = new EventWaitHandle(
            initialState: false,
            mode: EventResetMode.AutoReset,
            name: "AltKey_RestoreWindow_Event");
        static bool IsClipboardComError(System.Runtime.InteropServices.COMException ex)
            => ex.ErrorCode >= unchecked((int)0x800401D0) && ex.ErrorCode <= unchecked((int)0x800401D3);

        var _shownErrors = new System.Collections.Generic.HashSet<string>();

        DispatcherUnhandledException += (s, args) =>
        {
            args.Handled = true;

            if (args.Exception is System.Runtime.InteropServices.COMException comEx
                && IsClipboardComError(comEx))
            {
                return;
            }

            LogError(args.Exception);
            var key = args.Exception.GetType().FullName + args.Exception.Message;
            if (_shownErrors.Add(key))
            {
                System.Windows.MessageBox.Show(
                    $"예기치 않은 오류가 발생했습니다:\n{args.Exception.Message}\n\n로그: altkey-error.log",
                    "AltKey 오류",
                    System.Windows.MessageBoxButton.OK,
                    System.Windows.MessageBoxImage.Error);
            }
        };

        AppDomain.CurrentDomain.UnhandledException += (s, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                if (ex is System.Runtime.InteropServices.COMException comEx
                    && IsClipboardComError(comEx))
                {
                    return;
                }
                LogError(ex);
            }
        };

        try
        {
            var services = new ServiceCollection();

            services.AddSingleton<ConfigService>();
            services.AddSingleton<LayoutService>();
            services.AddSingleton<ILayoutRepository, LayoutRepository>();
            services.AddSingleton<InputService>();
            services.AddSingleton<WindowService>();
            services.AddSingleton<ProfileService>();
            services.AddSingleton<TrayService>();
            services.AddSingleton<ThemeService>();
            services.AddSingleton<AccessibilityNavigationService>();
            services.AddSingleton<StartupService>();
            services.AddSingleton<SoundService>();
            services.AddSingleton<ClipboardService>();
            services.AddSingleton<ScratchPadService>();
            services.AddSingleton<SettingsBackupService>();
            services.AddSingleton<UpdateService>();
            services.AddSingleton<DownloadService>();
            services.AddSingleton<InstallerService>();
            services.AddSingleton<OskLauncherService>();
            services.AddSingleton<AccessibilityService>();
            services.AddSingleton<Func<string, WordFrequencyStore>>(_ => lang => new WordFrequencyStore(lang));
            services.AddSingleton<Func<string, BigramFrequencyStore>>(_ => lang => new BigramFrequencyStore(lang));
            services.AddSingleton<KoreanDictionary>();
            services.AddSingleton<EnglishDictionary>();
            services.AddSingleton<IUserDictionaryRepository, UserDictionaryRepository>();
            services.AddSingleton<KoreanInputModule>();
            services.AddSingleton<IInputLanguageModule>(sp => sp.GetRequiredService<KoreanInputModule>());
            services.AddSingleton<ImeStateService>();
            services.AddSingleton<AutoCompleteService>();
            services.AddSingleton<LiveRegionService>();
            services.AddSingleton<AiService>();
            services.AddSingleton<AiTextCaptureService>();
            services.AddSingleton<ISidecarProcess, SidecarProcessManager>();
            services.AddSingleton<ModelStore>();
            services.AddSingleton<LocalGgufBackend>();
            services.AddSingleton<ToolsReloadSignalService>();

            services.AddSingleton<KeyboardViewModel>();
            services.AddSingleton<ClipboardViewModel>();
            services.AddSingleton<ScratchPadViewModel>();
            services.AddSingleton<SettingsViewModel>();
            services.AddSingleton<MainViewModel>();
            services.AddSingleton<SuggestionBarViewModel>();
            services.AddSingleton<AnchoredPanelService>();
            services.AddSingleton<MainWindow>();

            Services = services.BuildServiceProvider();

            var themeService = Services.GetRequiredService<ThemeService>();
            var config       = Services.GetRequiredService<ConfigService>();
            themeService.Apply(config.Current.Theme);

            var soundService = Services.GetRequiredService<SoundService>();
            soundService.Configure(
                config.Current.SoundEnabled,
                config.Current.SoundFilePath,
                config.Current.SoundVolumePercent,
                config.Current.SoundPreset);

            _configService = config;
            _configService.ConfigChanged += OnConfigChanged;
            UpdateScaledFontSize();

            var profileService = Services.GetRequiredService<ProfileService>();
            profileService.Start();

            var inputService = Services.GetRequiredService<InputService>();
#if !SANDBOX_TEST
            profileService.ElevatedAppDetected += () => inputService.NotifyElevatedApp();
#endif

            if (inputService.IsElevated && config.Current.AutoCompleteEnabled)
            {
                config.Current.AutoCompleteEnabled = false;
                config.Save();
            }

            if (!inputService.IsElevated)
            {
                var targetMode = config.Current.AutoCompleteEnabled ? InputMode.Unicode : InputMode.VirtualKey;
                inputService.TrySetMode(targetMode);
            }

            var window = Services.GetRequiredService<MainWindow>();
            window.Show();

            _ = Task.Run(() => TryLaunchResidentTools());

            RegisterRestoreWindowHandler();

            _ = Services.GetRequiredService<ToolsReloadSignalService>();

            Services.GetRequiredService<AccessibilityNavigationService>().Start();

            _ = Task.Run(async () =>
            {
                if (PathResolver.IsMsix)
                    return;

                var updateSvc = Services.GetRequiredService<UpdateService>();
                var (hasUpdate, version, url, installerUrl) = await updateSvc.CheckAsync();
                if (hasUpdate)
                {
                    Dispatcher.Invoke(() =>
                    {
                        var vm = Services.GetRequiredService<ViewModels.MainViewModel>();
                        vm.UpdateVersion = version;
                        vm.UpdateUrl = url;
                        vm.UpdateInstallerUrl = installerUrl;
                    });
                }
            });

            var elapsed = Environment.TickCount64 - _startTick;
            Debug.WriteLine($"[AltKey] Startup time: {elapsed}ms");

            var memMb = GC.GetTotalMemory(false) / (1024.0 * 1024.0);
            Debug.WriteLine($"[AltKey] Initial managed memory: {memMb:F1} MB");
        }
        catch (Exception ex)
        {
            LogError(ex);
            System.Windows.MessageBox.Show(
                ex.ToString(), "AltKey Startup Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
            Shutdown();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        ToolsIpc.TrySend("exit", timeoutMs: 300);

        try
        {
            if (Services.GetService<InputService>() is { } inputService)
                ModifierSafety.PrepareForAppExit(inputService, "App.OnExit");
        }
        catch {  }

        try
        {
            Services.GetService<KoreanDictionary>()?.Flush();
            Services.GetService<EnglishDictionary>()?.Flush();
        }
        catch {  }

        if (Services is IDisposable d) d.Dispose();

        _restoreWindowWaitHandle?.Unregister(null);
        _restoreWindowWaitHandle = null;
        _restoreWindowEvent?.Dispose();
        _restoreWindowEvent = null;

        _instanceMutex?.ReleaseMutex();
        _instanceMutex?.Dispose();
        _instanceMutex = null;

        base.OnExit(e);
    }

    private static void TryLaunchResidentTools()
    {
        try
        {
            var exePath = PathResolver.ToolsExePath;
            if (!File.Exists(exePath))
            {
                return;
            }

            var arguments = $"--resident --main-pid {Environment.ProcessId}";
            if (PathResolver.IsPortable)
            {
                arguments += $" --data-dir \"{PathResolver.DataDir}\"";
            }

            Process.Start(new ProcessStartInfo(exePath)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                Arguments = arguments,
            });
        }
        catch
        {
        }
    }

    private void OnConfigChanged(string? propertyName)
    {
        if (propertyName == nameof(AppConfig.KeyFontScalePercent))
        {
            UpdateScaledFontSize();
        }
    }

    private void UpdateScaledFontSize()
    {
        if (_configService == null) return;

        int scalePercent = _configService.Current.KeyFontScalePercent;
        double baseSize = 13.0;
        double scaled = baseSize * scalePercent / 100.0;

        var currentApp = System.Windows.Application.Current;
        if (currentApp != null)
        {
            currentApp.Resources["ScaledKeyFontSize"] = scaled;
            currentApp.Resources["ScaledSubLabelFontSize"] = 8.0 * scalePercent / 100.0;

            currentApp.Resources["ScaledSettingsSubFontSize"] = 11.0 * scalePercent / 100.0;
            currentApp.Resources["ScaledSettingsBaseFontSize"] = 12.0 * scalePercent / 100.0;
            currentApp.Resources["ScaledSettingsBodyLargeFontSize"] = 14.0 * scalePercent / 100.0;
            currentApp.Resources["ScaledSettingsHeadingFontSize"] = 16.0 * scalePercent / 100.0;
            currentApp.Resources["ScaledToolTitleFontSize"] = 22.0 * scalePercent / 100.0;
            currentApp.Resources["SettingsLogoSize"] = 40.0 * scalePercent / 100.0;
            currentApp.Resources["SettingsTabIconSize"] = 20.0 * scalePercent / 100.0;
        }

        var percent = scalePercent;
        _ = Task.Run(() => ToolsIpc.TrySend($"font-scale {percent}"));
    }

    private const long MaxErrorLogBytes = 5 * 1024 * 1024;

    internal static void LogError(Exception ex)
    {
        try
        {
            var logPath = Path.Combine(
                PathResolver.DataDir, "altkey-error.log");
            RotateErrorLogIfNeeded(logPath);
            File.AppendAllText(logPath,
                $"[{DateTime.Now:u}] {ex}\n\n");
        }
        catch {  }
    }

    private static void RotateErrorLogIfNeeded(string logPath)
    {
        if (!File.Exists(logPath))
        {
            return;
        }

        var size = new FileInfo(logPath).Length;
        if (size <= MaxErrorLogBytes)
        {
            return;
        }

        var oldPath = logPath + ".old";
        try { File.Delete(oldPath); } catch {  }
        File.Move(logPath, oldPath);
    }

    private static void SignalExistingInstanceToRestore()
    {
        try
        {
            using var restoreEvent = EventWaitHandle.OpenExisting("AltKey_RestoreWindow_Event");
            restoreEvent.Set();
        }
        catch (WaitHandleCannotBeOpenedException)
        {
        }
    }

    private void RegisterRestoreWindowHandler()
    {
        if (_restoreWindowEvent is null)
            return;

        _restoreWindowWaitHandle = ThreadPool.RegisterWaitForSingleObject(
            _restoreWindowEvent,
            static (_, _) =>
            {
                Current.Dispatcher.Invoke(() =>
                {
                    if (Services.GetService<TrayService>() is { } trayService)
                    {
                        trayService.ShowWindowFromExternalActivation();
                    }
                });
            },
            state: null,
            millisecondsTimeOutInterval: Timeout.Infinite,
            executeOnlyOnce: false);
    }
}
