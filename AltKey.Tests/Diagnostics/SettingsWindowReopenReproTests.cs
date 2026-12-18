using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using AltKey.Services;
using AltKey.Themes;
using AltKey.ViewModels;
using AltKey.Views;

namespace AltKey.Tests.Diagnostics;

public class SettingsWindowReopenReproTests
{
    private const int StaStackSizeBytes = 64 * 1024 * 1024;

    [Fact]
    public void Reopen_settings_window_cycles_without_feedback_loop()
    {
        var tempDir = CreateTempDataDir();
        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateSettingsViewModel(configService);

            var configCount = 0;
            configService.ConfigChanged += _ => Interlocked.Increment(ref configCount);

            RunOnSta(() =>
            {
                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                MergeAppResources(app);

                for (var i = 1; i <= 3; i++)
                {
                    viewModel.OpenSettingsCommand.Execute(null);
                    Pump(app, 500);

                    var win = Application.Current.Windows.OfType<SettingsWindow>().FirstOrDefault();
                    Assert.NotNull(win);
                    win!.Close();
                    Pump(app, 200);
                }

                app.Shutdown();
            });

            Assert.True(configCount < 100,
                $"설정 창 재오픈에서 바인딩 피드백 루프 의심: configCount={configCount}");
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    private static void RunOnSta(Action action)
    {
        Exception? captured = null;
        var completed = false;
        var thread = new Thread(new ParameterizedThreadStart(_ =>
        {
            try { action(); completed = true; }
            catch (Exception ex) { captured = ex; }
        }), StaStackSizeBytes);
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join(TimeSpan.FromSeconds(90));
        if (captured != null) throw captured;
        if (thread.IsAlive) throw new TimeoutException("STA thread did not finish in 90s");
        if (!completed) throw new InvalidOperationException("STA thread terminated before completing (possible stack overflow)");
    }

    private static void Pump(Application app, int milliseconds)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < milliseconds)
        {
            var frame = new DispatcherFrame();
            app.Dispatcher.BeginInvoke(new Action(() => frame.Continue = false), DispatcherPriority.SystemIdle);
            Dispatcher.PushFrame(frame);
        }
    }

    private static void MergeAppResources(Application app)
    {
        var rd = new ResourceDictionary();
        rd.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/AltKey;component/Themes/Generic.xaml", UriKind.Relative) });
        rd.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/AltKey;component/Themes/DarkTheme.xaml", UriKind.Relative) });
        rd.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/AltKey;component/Themes/SettingsControls.xaml", UriKind.Relative) });
        rd.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/AltKey;component/Themes/FluentControls.xaml", UriKind.Relative) });

        var fontFamily = new FontFamily("NanumGothic, Malgun Gothic, Segoe UI");
        rd["AppFontFamily"] = fontFamily;
        rd[typeof(Control)] = new Style(typeof(Control)) { Setters = { new Setter(Control.FontFamilyProperty, fontFamily) } };
        rd[typeof(TextBlock)] = new Style(typeof(TextBlock)) { Setters = { new Setter(TextBlock.FontFamilyProperty, fontFamily) } };

        rd["ProgressToOffsetConverter"] = new ProgressToOffsetConverter();
        rd["BoolToVis"] = new AltKey.Converters.BoolToVisibilityConverter();
        rd["InvBoolToVis"] = new InverseBoolToVisibilityConverter();
        rd["GapToRightMargin"] = new GapToRightMarginConverter();
        rd["BoolToStar"] = new BoolToStarConverter();

        rd["ScaledKeyFontSize"] = 13.0;
        rd["ScaledSubLabelFontSize"] = 8.0;
        rd["ScaledSettingsSubFontSize"] = 11.0;
        rd["ScaledSettingsBaseFontSize"] = 12.0;
        rd["ScaledSettingsBodyLargeFontSize"] = 14.0;
        rd["ScaledSettingsHeadingFontSize"] = 16.0;
        rd["ScaledToolTitleFontSize"] = 22.0;
        rd["SettingsLogoSize"] = 40.0;
        rd["SettingsTabIconSize"] = 20.0;

        app.Resources = rd;
    }

    private static SettingsViewModel CreateSettingsViewModel(ConfigService configService)
    {
        var localBackend = new LocalGgufBackend(new SidecarProcessManager(), new ModelStore(), configService);
        return new SettingsViewModel(
            configService,
            new ThemeService(configService),
            new LayoutService(),
            new StartupService(),
            new SoundService(),
            new UpdateService(),
            new DownloadService(),
            new InstallerService(),
            new AiService(configService, localBackend),
            new ModelStore(),
            localBackend,
            new SettingsBackupService(),
            new ClipboardService(),
            new ScratchPadService(),
            new KoreanDictionary(lang => new WordFrequencyStore(lang), lang => new BigramFrequencyStore(lang)),
            new EnglishDictionary(lang => new WordFrequencyStore(lang), lang => new BigramFrequencyStore(lang)));
    }

    private static string CreateTempDataDir()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "AltKeyTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        return tempDir;
    }

    private static void ResetDataDir(string tempDir)
    {
        PathResolver.OverrideDataDir(null);
        if (Directory.Exists(tempDir))
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}