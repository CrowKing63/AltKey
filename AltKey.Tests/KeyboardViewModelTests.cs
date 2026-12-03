using AltKey.Models;
using AltKey.Services;
using AltKey.Services.InputLanguage;
using AltKey.Tests.InputLanguage;
using AltKey.ViewModels;

namespace AltKey.Tests;

public class KeyboardViewModelTests
{
    [Fact]
    public void KeySlotVm_uses_function_label_when_function_layer_active()
    {
        var slotVm = CreateSlotVm(new KeySlot(
            "A", null, new SendKeyAction("VK_A"), 1.0, 1.0, "", 0.0,
            "a", null,
            new SendKeyAction("VK_F1"), "F1", null, "f1", null));

        slotVm.ActiveSubmode = InputSubmode.HangulJamo;
        slotVm.SetModifierDisplayState(showShiftLabels: false, isCapsLockOn: false);
        slotVm.SetFunctionLayerState(FunctionLayerState.OneShot);

        Assert.Equal("F1", slotVm.DisplayLabel);
        Assert.Equal("f1", slotVm.SubLabelText);
    }

    [Fact]
    public void KeySlotVm_caps_lock_uppercases_only_alphabetic_english_label()
    {
        var alphabetSlot = CreateSlotVm(new KeySlot(
            "ㅁ", null, new SendKeyAction("VK_A"), 1.0, 1.0, "", 0.0,
            "a", null));
        var symbolSlot = CreateSlotVm(new KeySlot(
            "1", "!", new SendKeyAction("VK_1"), 1.0, 1.0, "", 0.0,
            "1", "!"));

        alphabetSlot.ActiveSubmode = InputSubmode.QuietEnglish;
        symbolSlot.ActiveSubmode = InputSubmode.QuietEnglish;

        alphabetSlot.SetModifierDisplayState(showShiftLabels: false, isCapsLockOn: true);
        symbolSlot.SetModifierDisplayState(showShiftLabels: false, isCapsLockOn: true);

        Assert.Equal("A", alphabetSlot.DisplayLabel);
        Assert.Equal("1", symbolSlot.DisplayLabel);
    }

    [Fact]
    public void KeySlotVm_reports_function_toggle_accessibility_help()
    {
        var slotVm = CreateSlotVm(new KeySlot(
            "Fn", null, new ToggleFunctionLayerAction()));

        slotVm.SetFunctionLayerState(FunctionLayerState.OneShot);
        Assert.Equal("Fn 한 번만 적용", slotVm.AccessibleHelp);

        slotVm.SetFunctionLayerState(FunctionLayerState.Locked);
        Assert.Equal("Fn 고정 상태", slotVm.AccessibleHelp);
    }

    [Fact]
    public void KeySlotVm_marks_function_accent_only_for_fn_targets()
    {
        var baseKey = CreateSlotVm(new KeySlot(
            "A", null, new SendKeyAction("VK_A")));
        var fnTargetKey = CreateSlotVm(new KeySlot(
            "A", null, new SendKeyAction("VK_A"), 1.0, 1.0, "", 0.0,
            null, null,
            new SendKeyAction("VK_F1")));
        var fnToggleKey = CreateSlotVm(new KeySlot(
            "Fn", null, new ToggleFunctionLayerAction()));

        Assert.False(baseKey.HasFunctionLayerAccent);
        Assert.True(fnTargetKey.HasFunctionLayerAccent);
        Assert.True(fnToggleKey.HasFunctionLayerAccent);
    }

    [Fact]
    public void KeySlotVm_shows_shift_label_in_sublabel_for_digit_key()
    {
        var digitSlot = CreateSlotVm(new KeySlot(
            "2", "@", new SendKeyAction("VK_2"), 1.0, 1.0, "", 0.0, null, null));

        digitSlot.ActiveSubmode = InputSubmode.HangulJamo;
        digitSlot.SetModifierDisplayState(showShiftLabels: false, isCapsLockOn: false);

        Assert.Equal("@", digitSlot.SubLabelText);

        digitSlot.SetModifierDisplayState(showShiftLabels: true, isCapsLockOn: false);

        Assert.Equal("2", digitSlot.SubLabelText);
    }

    [Fact]
    public void KeySlotVm_shows_shift_label_in_sublabel_for_punctuation_key()
    {
        var punctSlot = CreateSlotVm(new KeySlot(
            "/", "?", new SendKeyAction("VK_OEM_2"), 1.0, 1.0, "", 0.0, null, null));

        punctSlot.ActiveSubmode = InputSubmode.HangulJamo;
        punctSlot.SetModifierDisplayState(showShiftLabels: false, isCapsLockOn: false);

        Assert.Equal("?", punctSlot.SubLabelText);

        punctSlot.SetModifierDisplayState(showShiftLabels: true, isCapsLockOn: false);

        Assert.Equal("/", punctSlot.SubLabelText);
    }

    private static KeySlotVm CreateSlotVm(KeySlot slot)
    {
        var autoComplete = new AutoCompleteService(new FakeInputLanguageModule(), new KoreanDictionaryTestable(), new EnglishDictionaryTestable(), new ConfigService(), new FakeInputService(), new StubImeStateService());
        var vm = new KeySlotVm(slot, autoComplete);
        vm.RefreshDisplay();
        return vm;
    }

    [Fact]
    public void KeySlotVm_reports_toggle_held_accessibility_help()
    {
        var slotVm = CreateSlotVm(new KeySlot(
            "⇧", null, new SendKeyAction("VK_SHIFT"), 1.0, 1.0, "", 0.0,
            null, null, null, null, null, null, null, true));

        slotVm.IsToggleHeld = true;
        Assert.Equal("키를 누르고 있는 상태, 다시 누르면 해제", slotVm.AccessibleHelp);

        slotVm.IsToggleHeld = false;
        Assert.Equal("", slotVm.AccessibleHelp);
    }

    [Fact]
    public void KeyPressed_toggle_hold_key_holds_virtual_key_until_next_press()
    {
        RunSta(() =>
        {
            var (vm, input, _) = CreateKeyboardVm();
            vm.LoadLayout(CreateToggleHoldLayout());

            var slot = vm.Columns[0].Rows[0].Keys[0].Slot;

            vm.KeyPressedCommand.Execute(slot);
            Assert.True(input.IsHeldKey(VirtualKeyCode.VK_SHIFT));
            Assert.Contains(VirtualKeyCode.VK_SHIFT, input.KeyDowns);
            Assert.DoesNotContain(VirtualKeyCode.VK_SHIFT, input.KeyPresses);
            Assert.True(vm.Columns[0].Rows[0].Keys[0].IsToggleHeld);

            vm.KeyPressedCommand.Execute(slot);
            Assert.False(input.IsHeldKey(VirtualKeyCode.VK_SHIFT));
            Assert.Contains(VirtualKeyCode.VK_SHIFT, input.KeyUps);
            Assert.False(vm.Columns[0].Rows[0].Keys[0].IsToggleHeld);

            vm.Dispose();
        });
    }

    [Fact]
    public void KeyPressed_non_toggle_send_key_sends_discrete_press_not_hold()
    {
        RunSta(() =>
        {
            var (vm, input, _) = CreateKeyboardVm();
            vm.LoadLayout(CreatePlainLayout());

            var slot = vm.Columns[0].Rows[0].Keys[0].Slot;

            vm.KeyPressedCommand.Execute(slot);

            Assert.Contains(VirtualKeyCode.VK_A, input.KeyPresses);
            Assert.False(input.IsHeldKey(VirtualKeyCode.VK_A));
            Assert.DoesNotContain(VirtualKeyCode.VK_A, input.KeyDowns);

            vm.Dispose();
        });
    }

    [Fact]
    public void LoadLayout_releases_held_toggle_key()
    {
        RunSta(() =>
        {
            var (vm, input, _) = CreateKeyboardVm();
            vm.LoadLayout(CreateToggleHoldLayout());

            var slot = vm.Columns[0].Rows[0].Keys[0].Slot;
            vm.KeyPressedCommand.Execute(slot);
            Assert.True(input.IsHeldKey(VirtualKeyCode.VK_SHIFT));

            vm.LoadLayout(CreatePlainLayout());
            Assert.False(input.IsHeldKey(VirtualKeyCode.VK_SHIFT));

            vm.Dispose();
        });
    }

    private static (KeyboardViewModel vm, TestSlotFactory.TrackingInputService input, ConfigService config) CreateKeyboardVm()
    {
        var input = new TestSlotFactory.TrackingInputService();
        var config = new ConfigService();
        var koDict = new KoreanDictionaryTestable();
        var enDict = new EnglishDictionaryTestable();
        var autoComplete = new AutoCompleteService(new FakeInputLanguageModule(), koDict, enDict, config, input, new StubImeStateService());
        var suggestionBar = new SuggestionBarViewModel(autoComplete, input, config, koDict, enDict, new SoundService());
        var imeState = new StubImeStateService();
        var vm = new KeyboardViewModel(input, new SoundService(), autoComplete, config,
            new LiveRegionService(), new AccessibilityService(config), suggestionBar, imeState, new ProfileService());
        return (vm, input, config);
    }

    [Fact]
    public void KeyPressed_toggle_hold_key_repeats_while_active_without_repeat_setting()
    {
        RunSta(() =>
        {
            var (vm, input, _) = CreateKeyboardVm();
            vm.LoadLayout(CreateToggleHoldLayout());

            var slot = vm.Columns[0].Rows[0].Keys[0].Slot;
            vm.KeyPressedCommand.Execute(slot);
            Assert.True(input.IsHeldKey(VirtualKeyCode.VK_SHIFT));

            for (int i = 0; i < 5; i++)
                vm.ToggleHoldTick(VirtualKeyCode.VK_SHIFT);

            Assert.Equal(1 + 5, input.KeyDowns.Count(k => k == VirtualKeyCode.VK_SHIFT));
            Assert.DoesNotContain(VirtualKeyCode.VK_SHIFT, input.KeyPresses);

            vm.KeyPressedCommand.Execute(slot);
            Assert.False(input.IsHeldKey(VirtualKeyCode.VK_SHIFT));
            Assert.Contains(VirtualKeyCode.VK_SHIFT, input.KeyUps);

            vm.ToggleHoldTick(VirtualKeyCode.VK_SHIFT);
            Assert.Equal(1 + 5, input.KeyDowns.Count(k => k == VirtualKeyCode.VK_SHIFT));

            vm.Dispose();
        });
    }

    private static LayoutConfig CreateToggleHoldLayout() =>
        new("toggle-hold-test", null,
        [
            new KeyColumn(0,
            [
                new KeyRow([
                    new KeySlot("⇧", null, new SendKeyAction("VK_SHIFT"), 1.0, 1.0, "", 0.0,
                        null, null, null, null, null, null, null, true)
                ])
            ])
        ]);

    private static LayoutConfig CreatePlainLayout() =>
        new("plain-test", null,
        [
            new KeyColumn(0,
            [
                new KeyRow([
                    new KeySlot("ㅁ", null, new SendKeyAction("VK_A"), 1.0, 1.0, "", 0.0, "a", null)
                ])
            ])
        ]);

    private static void RunSta(Action action)
    {
        Exception? captured = null;

        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                captured = ex;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (captured is not null)
            throw captured;
    }

    private sealed class FakeInputLanguageModule : IInputLanguageModule
    {
        public string LanguageCode => "ko";
        public InputSubmode ActiveSubmode { get; private set; } = InputSubmode.HangulJamo;
        public string ComposeStateLabel => "가";
        public string CurrentWord => "";
        public event Action<IReadOnlyList<string>>? SuggestionsChanged { add { } remove { } }
        public event Action<InputSubmode>? SubmodeChanged { add { } remove { } }
        public bool HandleKey(KeySlot slot, KeyContext ctx) => false;
        public (int backspaceCount, string fullWord, int prefixLength) AcceptSuggestion(string suggestion) => (0, suggestion, 0);
        public string? LastCommittedWord => null;
        public void NotifyWordCommitted(string word) { }
        public void ToggleSubmode() { }
        public void SetInputLanguage(InputSubmode submode) => ActiveSubmode = submode;
        public void OnSeparator() { }
        public void Reset() { }
        public void CommitCurrentWord() { }
        public void CancelComposition() { }
        public void MarkTrailingSpacePending() { }
        public void ClearPendingTrailingSpace() { }
    }
}
