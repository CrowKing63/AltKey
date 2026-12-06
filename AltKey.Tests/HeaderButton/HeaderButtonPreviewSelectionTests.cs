using System.IO;
using AltKey.Models;
using AltKey.Services;
using AltKey.ViewModels;

namespace AltKey.Tests.HeaderButton;

public class HeaderButtonPreviewSelectionTests
{
    [Fact]
    public void SelectHeaderButtonCommand_selects_and_toggles_off_without_saving()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateViewModel(configService);

            Assert.Null(viewModel.SelectedHeaderButton);
            Assert.Null(viewModel.SelectedHeaderButtonId);
            Assert.False(viewModel.HasSelectedHeaderButton);
            Assert.Equal("", viewModel.SelectedHeaderButtonDetail);

            var first = viewModel.HeaderButtons.First();
            Assert.False(first.Visible);

            viewModel.SelectHeaderButtonCommand.Execute(first);
            Assert.Same(first, viewModel.SelectedHeaderButton);
            Assert.Equal(HeaderButtonConfig.IdScratchPad, viewModel.SelectedHeaderButtonId);
            Assert.True(viewModel.HasSelectedHeaderButton);
            Assert.False(viewModel.CanMoveSelectedHeaderButtonUp);
            Assert.True(viewModel.CanMoveSelectedHeaderButtonDown);

            viewModel.SelectHeaderButtonCommand.Execute(first);
            Assert.Null(viewModel.SelectedHeaderButton);
            Assert.False(viewModel.HasSelectedHeaderButton);
            Assert.False(viewModel.CanMoveSelectedHeaderButtonUp);
            Assert.False(viewModel.CanMoveSelectedHeaderButtonDown);

            var second = viewModel.HeaderButtons.Skip(1).First();
            var third = viewModel.HeaderButtons.Skip(2).First();

            viewModel.SelectHeaderButtonCommand.Execute(second);
            Assert.Equal(HeaderButtonConfig.IdAi, viewModel.SelectedHeaderButtonId);

            viewModel.SelectHeaderButtonCommand.Execute(third);
            Assert.Equal(HeaderButtonConfig.IdClipboard, viewModel.SelectedHeaderButtonId);

            Assert.Empty(viewModel.LimitMessages);
            Assert.Equal(6, configService.Current.HeaderButtons.Count);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void MoveCommands_respect_side_boundaries_and_keep_selection()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            configService.Update(config => config.HeaderButtons =
            [
                Custom("custom-l1", "Left"),
                Custom("custom-l2", "Left"),
                Custom("custom-r1", "Right"),
                Custom("custom-r2", "Right"),
            ]);

            var viewModel = CreateViewModel(configService);

            Assert.False(viewModel.CanMoveSelectedHeaderButtonUp);
            Assert.False(viewModel.CanMoveSelectedHeaderButtonDown);

            var l1 = viewModel.HeaderButtons.First(button => button.Id == "custom-l1");
            viewModel.SelectHeaderButtonCommand.Execute(l1);
            Assert.False(viewModel.CanMoveSelectedHeaderButtonUp);
            Assert.True(viewModel.CanMoveSelectedHeaderButtonDown);

            viewModel.MoveHeaderButtonDownCommand.Execute(l1);

            Assert.Equal(
                ["custom-l2", "custom-l1", "custom-r1", "custom-r2"],
                viewModel.HeaderButtons.Select(button => button.Id));
            Assert.Equal(
                ["custom-l2", "custom-l1", "custom-r1", "custom-r2"],
                configService.Current.HeaderButtons.Select(button => button.Id));
            Assert.Equal("custom-l1", viewModel.SelectedHeaderButtonId);
            Assert.True(viewModel.CanMoveSelectedHeaderButtonUp);
            Assert.False(viewModel.CanMoveSelectedHeaderButtonDown);

            var l2 = viewModel.HeaderButtons.First(button => button.Id == "custom-l2");
            viewModel.SelectHeaderButtonCommand.Execute(l2);
            Assert.False(viewModel.CanMoveSelectedHeaderButtonUp);
            Assert.True(viewModel.CanMoveSelectedHeaderButtonDown);

            viewModel.MoveHeaderButtonUpCommand.Execute(l2);

            Assert.Equal(
                ["custom-l2", "custom-l1", "custom-r1", "custom-r2"],
                viewModel.HeaderButtons.Select(button => button.Id));
            Assert.Equal("custom-l2", viewModel.SelectedHeaderButtonId);

            var r1 = viewModel.HeaderButtons.First(button => button.Id == "custom-r1");
            viewModel.SelectHeaderButtonCommand.Execute(r1);
            Assert.False(viewModel.CanMoveSelectedHeaderButtonUp);
            Assert.True(viewModel.CanMoveSelectedHeaderButtonDown);

            viewModel.MoveHeaderButtonUpCommand.Execute(r1);

            Assert.Equal(
                ["custom-l2", "custom-l1", "custom-r1", "custom-r2"],
                viewModel.HeaderButtons.Select(button => button.Id));
            Assert.Equal("custom-r1", viewModel.SelectedHeaderButtonId);
            Assert.Empty(viewModel.LimitMessages);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void SideLimit_rejects_cross_side_move_and_restores_config()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            configService.Update(config => config.HeaderButtons =
            [
                .. config.HeaderButtons,
                Custom("custom-right-1", "Right"),
                Custom("custom-right-2", "Right"),
                Custom("custom-right-3", "Right"),
                Custom("custom-right-4", "Right"),
                Custom("custom-left-1", "Left"),
            ]);

            var viewModel = CreateViewModel(configService);

            var leftCustom = viewModel.HeaderButtons.First(button => button.Id == "custom-left-1");
            viewModel.SelectHeaderButtonCommand.Execute(leftCustom);

            viewModel.ToggleHeaderButtonPositionCommand.Execute(leftCustom);

            var message = Assert.Single(viewModel.LimitMessages);
            Assert.Equal("우측", message.SideName);
            Assert.Equal(8, message.MaxCount);

            Assert.Equal("Left", viewModel.HeaderButtons.First(button => button.Id == "custom-left-1").Position);
            Assert.Equal("custom-left-1", viewModel.SelectedHeaderButtonId);

            Assert.Equal("Left", configService.Current.HeaderButtons.First(button => button.Id == "custom-left-1").Position);
            Assert.Equal(8, configService.Current.HeaderButtons.Count(button => button.Visible && button.Position == "Right"));
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void HiddenChip_can_be_selected_and_re_enabled()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            var viewModel = CreateViewModel(configService);

            var scratchPad = viewModel.HeaderButtons.First(button => button.Id == HeaderButtonConfig.IdScratchPad);
            Assert.False(scratchPad.Visible);

            viewModel.SelectHeaderButtonCommand.Execute(scratchPad);
            viewModel.ToggleSelectedHeaderButtonVisibilityCommand.Execute(null);

            Assert.True(viewModel.HeaderButtons.First(button => button.Id == HeaderButtonConfig.IdScratchPad).Visible);
            Assert.True(configService.Current.HeaderButtons.First(button => button.Id == HeaderButtonConfig.IdScratchPad).Visible);
            Assert.Equal(HeaderButtonConfig.IdScratchPad, viewModel.SelectedHeaderButtonId);
            Assert.Empty(viewModel.LimitMessages);

            viewModel.ToggleSelectedHeaderButtonVisibilityCommand.Execute(null);

            Assert.False(configService.Current.HeaderButtons.First(button => button.Id == HeaderButtonConfig.IdScratchPad).Visible);
            Assert.Equal(HeaderButtonConfig.IdScratchPad, viewModel.SelectedHeaderButtonId);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    [Fact]
    public void Detail_describes_builtin_custom_and_hidden_states()
    {
        var tempDir = CreateTempDataDir();

        try
        {
            PathResolver.OverrideDataDir(tempDir);
            var configService = new ConfigService();
            configService.Update(config => config.HeaderButtons =
            [
                .. config.HeaderButtons,
                Custom("custom-detail", "Right"),
            ]);

            var viewModel = CreateViewModel(configService);

            var clipboard = viewModel.HeaderButtons.First(button => button.Id == HeaderButtonConfig.IdClipboard);
            viewModel.SelectHeaderButtonCommand.Execute(clipboard);

            var detail = viewModel.SelectedHeaderButtonDetail;
            Assert.Contains("클립보드", detail);
            Assert.Contains("내장", detail);
            Assert.Contains("우측 3번째", detail);
            Assert.Contains("표시 중", detail);
            Assert.Contains("클립보드 열기", detail);

            var ai = viewModel.HeaderButtons.First(button => button.Id == HeaderButtonConfig.IdAi);
            viewModel.SelectHeaderButtonCommand.Execute(ai);
            Assert.Contains("숨김", viewModel.SelectedHeaderButtonDetail);

            var custom = viewModel.HeaderButtons.First(button => button.Id == "custom-detail");
            viewModel.SelectHeaderButtonCommand.Execute(custom);

            var customDetail = viewModel.SelectedHeaderButtonDetail;
            Assert.Contains("커스텀", customDetail);
            Assert.Contains("단축키 custom-detail", customDetail);
            Assert.Contains("VK_A", customDetail);
        }
        finally
        {
            ResetDataDir(tempDir);
        }
    }

    private static HeaderButtonConfig Custom(string id, string position) => new()
    {
        Id = id,
        Kind = HeaderButtonKind.Custom,
        Visible = true,
        Position = position,
        DisplayMode = HeaderButtonDisplayMode.IconOnly,
        IconText = "커스텀",
        Tooltip = $"단축키 {id}",
        AccessibleName = $"단축키 {id}",
        CustomAction = new SendKeyAction("VK_A"),
    };

    private static RecordingSettingsViewModel CreateViewModel(ConfigService configService)
    {
        var localBackend = new LocalGgufBackend(new SidecarProcessManager(), new ModelStore(), configService);
        return new RecordingSettingsViewModel(configService, localBackend);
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

    private sealed class RecordingSettingsViewModel : SettingsViewModel
    {
        private readonly List<(string SideName, int MaxCount)> _limitMessages = [];

        public IReadOnlyList<(string SideName, int MaxCount)> LimitMessages => _limitMessages;

        public RecordingSettingsViewModel(ConfigService configService, LocalGgufBackend localBackend)
            : base(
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
                new EnglishDictionary(lang => new WordFrequencyStore(lang), lang => new BigramFrequencyStore(lang)))
        {
        }

        protected override void ShowHeaderButtonSideLimitMessage(string sideName, int maxCount)
            => _limitMessages.Add((sideName, maxCount));
    }
}