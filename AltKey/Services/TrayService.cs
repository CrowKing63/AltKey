using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Forms;
using AltKey.ViewModels;
using Application = System.Windows.Application;

namespace AltKey.Services;

public class TrayService : IDisposable
{
    private readonly LayoutService _layoutService;
    private readonly MainViewModel _mainViewModel;
    private readonly UpdateService _updateService;
    private readonly InputService _inputService;
    private readonly ConfigService _configService;

    private NotifyIcon _notifyIcon = null!;
    private Window?    _mainWindow;

    public TrayService(LayoutService layoutService, MainViewModel mainViewModel, UpdateService updateService, InputService inputService, ConfigService configService)
    {
        _layoutService = layoutService;
        _mainViewModel = mainViewModel;
        _updateService = updateService;
        _inputService = inputService;
        _configService = configService;

        _layoutService.LayoutsChanged += OnLayoutsChanged;
        _configService.ConfigChanged += OnConfigChanged;
    }

    private void OnLayoutsChanged()
    {
        if (_notifyIcon is not null)
        {
            var menu = BuildContextMenu();
            _notifyIcon.ContextMenuStrip = menu;
        }
    }

    private void OnConfigChanged(string? propertyName)
    {
        if (_notifyIcon is null)
        {
            return;
        }

        if (propertyName == nameof(Models.AppConfig.AskBeforeHideToTray))
        {
            _notifyIcon.ContextMenuStrip = BuildContextMenu();
        }
    }

    public void Initialize(Window window)
    {
        _mainWindow = window;

        _notifyIcon = new NotifyIcon
        {
            Text    = "AltKey",
            Visible = true,
        };

        try
        {
            var iconPath = System.IO.Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "Assets", "icon.ico");
            if (System.IO.File.Exists(iconPath))
                _notifyIcon.Icon = new System.Drawing.Icon(iconPath);
            else
                _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
        }
        catch
        {
            _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
        }

        var menu = BuildContextMenu();
        _notifyIcon.ContextMenuStrip = menu;
        _notifyIcon.MouseClick += OnTrayMouseClick;
    }

    private void OnTrayMouseClick(object? sender, System.Windows.Forms.MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
            ShowTrayMenu();
    }

    private void ShowTrayMenu()
    {
        if (_notifyIcon is null) return;
        typeof(NotifyIcon)
            .GetMethod("ShowContextMenu", BindingFlags.Instance | BindingFlags.NonPublic)?
            .Invoke(_notifyIcon, null);
    }


    private ContextMenuStrip BuildContextMenu()
    {
        var menu = new ContextMenuStrip();

        var asmVersion = Assembly.GetExecutingAssembly().GetName().Version;
        var versionText = $"AltKey v{asmVersion?.ToString(3) ?? "0.1.0"}";
        var versionItem = new ToolStripMenuItem(versionText) { Enabled = false };
        menu.Items.Add(versionItem);

        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("보이기/숨기기", null, (_, _) => ToggleVisibility());

        var skipCloseConfirmItem = new ToolStripMenuItem("닫기 확인 다시 묻지 않기")
        {
            Checked = !_configService.Current.AskBeforeHideToTray,
            CheckOnClick = false
        };
        skipCloseConfirmItem.Click += (_, _) => ToggleCloseConfirmPreference();
        menu.Items.Add(skipCloseConfirmItem);

        var layoutMenu = new ToolStripMenuItem("레이아웃");
        foreach (var name in _layoutService.GetAvailableLayouts())
        {
            var itemName = name;
            var item = new ToolStripMenuItem(itemName);
            item.Click += (_, _) =>
                Application.Current.Dispatcher.Invoke(() =>
                    _mainViewModel.SwitchLayout(itemName));
            layoutMenu.DropDownItems.Add(item);
        }
        menu.Items.Add(layoutMenu);

        menu.Items.Add(new ToolStripSeparator());

        menu.Items.Add("업데이트 확인", null, async (_, _) => await CheckForUpdateFromTray());

        menu.Items.Add("설정", null, (_, _) =>
            Application.Current.Dispatcher.Invoke(() =>
                _mainViewModel.Settings.OpenSettingsCommand.Execute(null)));
        menu.Items.Add("종료", null, (_, _) =>
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (Application.Current.MainWindow is MainWindow mw)
                    mw.IsShuttingDown = true;
                Application.Current.Shutdown();
            }));

        return menu;
    }


    private async Task CheckForUpdateFromTray()
    {
        try
        {
            if (PathResolver.IsMsix)
            {
                _notifyIcon.ShowBalloonTip(3000, "AltKey", "스토어 버전은 자동으로 업데이트됩니다.", ToolTipIcon.Info);
                return;
            }

            var (hasUpdate, version, url, installerUrl) = await _updateService.CheckAsync();

            if (string.IsNullOrEmpty(version))
            {
                _notifyIcon.ShowBalloonTip(3000, "AltKey", "업데이트를 확인할 수 없습니다.", ToolTipIcon.Warning);
                return;
            }

            if (hasUpdate)
            {
                _notifyIcon.ShowBalloonTip(
                    5000,
                    "AltKey 업데이트",
                    $"새 버전 {version}이 있습니다!\n설정에서 자동 설치하거나 GitHub에서 다운로드하세요.",
                    ToolTipIcon.Info);

                Application.Current.Dispatcher.Invoke(() =>
                {
                    _mainViewModel.UpdateVersion = version;
                    _mainViewModel.UpdateUrl = url;
                    _mainViewModel.UpdateInstallerUrl = installerUrl;
                });
            }
            else
            {
                _notifyIcon.ShowBalloonTip(3000, "AltKey", "최신 버전을 사용 중입니다.", ToolTipIcon.Info);
            }
        }
        catch (Exception ex)
        {
            _notifyIcon.ShowBalloonTip(3000, "AltKey", $"업데이트 오류: {ex.Message}", ToolTipIcon.Error);
        }
    }


    public void ToggleVisibility()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (_mainWindow is null) return;
            if (_mainWindow.IsVisible)
            {
                ModifierSafety.PrepareForWindowHide(_inputService, "TrayService.ToggleVisibility");
                _mainWindow.Hide();
            }
            else
            {
                _mainWindow.Show();
            }
        });
    }


    public void ShowWindowFromExternalActivation()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            if (_mainWindow is null)
                return;

            if (_mainWindow.WindowState == WindowState.Minimized)
            {
                _mainWindow.WindowState = WindowState.Normal;
            }

            if (!_mainWindow.IsVisible)
            {
                _mainWindow.Show();
            }
        });
    }

    public void ShowBalloon(string message)
    {
        _notifyIcon.ShowBalloonTip(3000, "AltKey", message, ToolTipIcon.Info);
    }

    private void ToggleCloseConfirmPreference()
    {
        var nextAskBeforeHideToTray = !_configService.Current.AskBeforeHideToTray;
        _configService.Update(
            c => c.AskBeforeHideToTray = nextAskBeforeHideToTray,
            nameof(Models.AppConfig.AskBeforeHideToTray));
    }

    public void Dispose() => _notifyIcon?.Dispose();
}
