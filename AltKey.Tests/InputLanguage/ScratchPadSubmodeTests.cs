using AltKey.Services;
using AltKey.Services.InputLanguage;

namespace AltKey.Tests.InputLanguage;

/// <summary>빠른 메모 전용 한/영 상태 저장·복원을 검증합니다.</summary>
public class ScratchPadSubmodeTests
{
    private static (AutoCompleteService service, KoreanInputModule module) Build()
    {
        var input = new FakeInputService { Mode = InputMode.VirtualKey };
        var ko = new KoreanDictionaryTestable();
        var en = new EnglishDictionaryTestable();
        var config = new ConfigService();
        var module = new KoreanInputModule(input, ko, en, config);
        var service = new AutoCompleteService(module, ko, en, config, input, new StubImeStateService());
        return (service, module);
    }

    /// 외부 창이 영어여도 패드를 열면 한글로 시작한다.
    [Fact]
    public void opening_pad_starts_korean_even_when_module_was_english()
    {
        var (service, module) = Build();
        module.SetInputLanguage(InputSubmode.QuietEnglish);

        service.BeginScratchPadSession();

        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
    }

    /// 패드에서 영어로 바꾼 뒤 외부 IME가 한글로 바뀌어도 패드 상태는 영어로 복원된다.
    [Fact]
    public void pad_toggle_survives_external_ime_sync()
    {
        var (service, module) = Build();
        service.BeginScratchPadSession();
        service.ToggleInputLanguage(forceUnicode: true);

        service.SyncFromImeStateWhenVirtualKey(ImeState.Korean);
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);

        service.ApplyScratchPadSubmode();
        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);
    }

    /// 외부 IME 동기화는 패드 전용 상태를 바꾸지 않는다 — 돌아오면 원래 상태로 복원된다.
    [Fact]
    public void external_ime_sync_never_overwrites_pad_state()
    {
        var (service, module) = Build();
        service.BeginScratchPadSession();
        service.ToggleInputLanguage(forceUnicode: true); // 영어

        service.SyncFromImeStateWhenVirtualKey(ImeState.Korean); // 외부 IME가 한글로 바뀜
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode); // 라벨은 외부 상태 따라감

        service.ApplyScratchPadSubmode();
        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode); // 패드 상태는 그대로
    }

    /// 패드를 닫았다가 다시 열면 기본값인 한글로 돌아간다.
    [Fact]
    public void reopening_pad_resets_to_korean()
    {
        var (service, module) = Build();
        service.BeginScratchPadSession();
        service.ToggleInputLanguage(forceUnicode: true);
        service.EndScratchPadSession();

        service.BeginScratchPadSession();

        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
    }

    /// 패드가 열려 있지 않으면 복원 호출은 아무 것도 하지 않는다.
    [Fact]
    public void apply_without_pad_session_leaves_state_untouched()
    {
        var (service, module) = Build();
        module.SetInputLanguage(InputSubmode.QuietEnglish);

        service.ApplyScratchPadSubmode();

        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);
    }

    /// 리셋(자동완성 ON·레이아웃 전환)은 패드 상태도 한글로 되돌린다.
    [Fact]
    public void reset_state_resets_pad_submode_to_korean()
    {
        var (service, module) = Build();
        service.BeginScratchPadSession();
        service.ToggleInputLanguage(forceUnicode: true);

        service.ResetState();

        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
        service.ApplyScratchPadSubmode();
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
    }

    /// 패드 포커스 시점과 외부 포그라운드 시퀀스가 같을 때만 패드가 실제 입력 대상이다.
    [Fact]
    public void pad_target_is_detected_only_until_external_foreground_changes()
    {
        var (service, _) = Build();
        service.MarkScratchPadFocused(5);

        Assert.True(service.IsScratchPadTarget(5));
        Assert.False(service.IsScratchPadTarget(6)); // 외부 창이 포커스를 가져감

        service.EndScratchPadSession();
        Assert.False(service.IsScratchPadTarget(5)); // 패드가 닫히면 대상 아님
    }

    /// 복원 시 SubmodeChanged가 발화돼 문자 키 라벨도 함께 갱신된다.
    [Fact]
    public void restore_notifies_submode_change_for_key_labels()
    {
        var (service, module) = Build();
        service.BeginScratchPadSession();
        service.ToggleInputLanguage(forceUnicode: true);
        service.SyncFromImeStateWhenVirtualKey(ImeState.Korean);

        var seen = new List<InputSubmode>();
        service.SubmodeChanged += seen.Add;
        service.ApplyScratchPadSubmode();

        Assert.Equal(new[] { InputSubmode.QuietEnglish }, seen);
    }
}
