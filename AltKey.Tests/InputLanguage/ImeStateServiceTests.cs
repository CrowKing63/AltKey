using AltKey.Services;
using AltKey.Services.InputLanguage;

namespace AltKey.Tests.InputLanguage;

public class ImeStateServiceTests
{
    [Fact]
    public void derive_closed_ime_is_english()
    {
        Assert.Equal(ImeState.English, ImeStateService.DeriveState(false, null, null));
    }

    [Fact]
    public void derive_native_conversion_bit_is_korean()
    {
        Assert.Equal(ImeState.Korean, ImeStateService.DeriveState(true, 0x00000001, null));
    }

    [Fact]
    public void derive_native_bit_with_other_flags_is_korean()
    {
        Assert.Equal(ImeState.Korean, ImeStateService.DeriveState(true, 0x00000009, null));
    }

    [Fact]
    public void derive_alphanumeric_conversion_is_english()
    {
        Assert.Equal(ImeState.English, ImeStateService.DeriveState(true, 0x00000000, null));
        Assert.Equal(ImeState.English, ImeStateService.DeriveState(true, 0x00000008, null));
    }

    [Fact]
    public void derive_conversion_wins_over_language_id()
    {
        Assert.Equal(ImeState.English, ImeStateService.DeriveState(true, 0x00000000, 0x0412));
        Assert.Equal(ImeState.Korean, ImeStateService.DeriveState(true, 0x00000001, 0x0409));
    }

    [Fact]
    public void refresh_keeps_last_state_when_own_window_is_foreground()
    {
        var stub = new OwnProcessStubImeStateService();
        stub.ObserveState(ImeState.Korean);
        var seen = new List<ImeState>();
        stub.StateChanged += seen.Add;

        stub.Refresh();

        Assert.Equal(ImeState.Korean, stub.CurrentState);
        Assert.Empty(seen);
    }

    private sealed class OwnProcessStubImeStateService : ImeStateService
    {
        protected override int RefreshThrottleMilliseconds => 0;
        protected override int StabilityMatchesRequired => 1;
        protected override bool IsOwnProcessForeground() => true;
        public override ImeState QueryForegroundImeState() => ImeState.English;
    }

    [Fact]
    public void last_refresh_flag_tracks_own_process_transition()
    {
        var stub = new ToggleOwnStubImeStateService { Own = true };

        stub.Refresh();
        Assert.True(stub.LastRefreshWasOwnProcess);

        stub.Own = false;
        stub.Refresh();
        Assert.False(stub.LastRefreshWasOwnProcess);
    }

    private sealed class ToggleOwnStubImeStateService : ImeStateService
    {
        public bool Own { get; set; }
        protected override int RefreshThrottleMilliseconds => 0;
        protected override int StabilityMatchesRequired => 1;
        protected override bool IsOwnProcessForeground() => Own;
        public override ImeState QueryForegroundImeState() => ImeState.English;
    }

    [Fact]
    public void refresh_fires_state_changed_only_when_state_changes()
    {
        var stub = new StubImeStateService { StubbedState = ImeState.Korean };
        var seen = new List<ImeState>();
        stub.StateChanged += s => seen.Add(s);

        stub.Refresh();
        stub.Refresh();
        stub.StubbedState = ImeState.English;
        stub.Refresh();
        stub.StubbedState = ImeState.Unknown;
        stub.Refresh();

        Assert.Equal(new[] { ImeState.Korean, ImeState.English, ImeState.Unknown }, seen);
        Assert.Equal(ImeState.Unknown, stub.CurrentState);
    }

    [Fact]
    public void sync_from_ime_state_sets_matching_submode_and_ignores_unknown()
    {
        var config = new ConfigService();
        var koDict = new KoreanDictionaryTestable();
        var enDict = new EnglishDictionaryTestable();
        var module = new KoreanInputModule(new FakeInputService(), koDict, enDict, config);
        var autoComplete = new AutoCompleteService(module, koDict, enDict, config,
            new FakeInputService(), new StubImeStateService());

        autoComplete.SyncFromImeState(ImeState.English);
        Assert.Equal(InputSubmode.QuietEnglish, autoComplete.ActiveSubmode);

        autoComplete.SyncFromImeState(ImeState.Korean);
        Assert.Equal(InputSubmode.HangulJamo, autoComplete.ActiveSubmode);

        autoComplete.SyncFromImeState(ImeState.Unknown);
        Assert.Equal(InputSubmode.HangulJamo, autoComplete.ActiveSubmode);
    }

    [Fact]
    public void derive_unknown_conversion_falls_back_to_korean_language_id()
    {
        Assert.Equal(ImeState.Korean, ImeStateService.DeriveState(true, null, 0x0412));
    }

    [Fact]
    public void derive_unknown_conversion_with_non_korean_language_id_is_unknown()
    {
        Assert.Equal(ImeState.Unknown, ImeStateService.DeriveState(true, null, 0x0409));
    }

    [Fact]
    public void derive_unknown_conversion_without_language_id_is_unknown()
    {
        Assert.Equal(ImeState.Unknown, ImeStateService.DeriveState(true, null, null));
    }
}

public class ImeStateServiceStabilizationTests
{
    private sealed class DelayedStubImeStateService : ImeStateService
    {
        public ImeState StubbedState { get; set; } = ImeState.Unknown;
        protected override int RefreshThrottleMilliseconds => 0;
        protected override int StabilityMatchesRequired => 2;
        protected override bool IsOwnProcessForeground() => false;
        public override ImeState QueryForegroundImeState() => StubbedState;
    }

    [Fact]
    public void refresh_waits_for_consecutive_matches_before_firing()
    {
        var stub = new DelayedStubImeStateService { StubbedState = ImeState.Korean };
        var seen = new List<ImeState>();
        stub.StateChanged += s => seen.Add(s);

        stub.Refresh();
        Assert.Empty(seen);
        stub.Refresh();
        Assert.Equal(new[] { ImeState.Korean }, seen);

        stub.Refresh();
        Assert.Single(seen);
        Assert.Equal(ImeState.Korean, seen[0]);
    }

    [Fact]
    public void refresh_does_not_fire_while_flapping_and_fires_after_agreement()
    {
        var stub = new DelayedStubImeStateService { StubbedState = ImeState.Korean };
        var seen = new List<ImeState>();
        stub.StateChanged += s => seen.Add(s);

        stub.Refresh();
        stub.StubbedState = ImeState.English;
        stub.Refresh();
        stub.StubbedState = ImeState.Korean;
        stub.Refresh();
        Assert.Empty(seen);

        stub.StubbedState = ImeState.English;
        stub.Refresh();
        stub.Refresh();
        Assert.Equal(new[] { ImeState.English }, seen);
    }

    [Fact]
    public void refresh_fires_unknown_immediately_when_transitions_to_unknown()
    {
        var stub = new DelayedStubImeStateService { StubbedState = ImeState.Korean };
        var seen = new List<ImeState>();
        stub.StateChanged += s => seen.Add(s);

        stub.Refresh();
        stub.Refresh();
        Assert.Equal(new[] { ImeState.Korean }, seen);

        stub.StubbedState = ImeState.Unknown;
        stub.Refresh();
        Assert.Equal(new[] { ImeState.Korean, ImeState.Unknown }, seen);
    }

    [Fact]
    public void observe_state_clears_pending_so_next_stable_state_fires_after_stabilization()
    {
        var stub = new DelayedStubImeStateService { StubbedState = ImeState.Korean };
        var seen = new List<ImeState>();
        stub.StateChanged += s => seen.Add(s);

        stub.Refresh();
        Assert.Empty(seen);

        stub.ObserveState(ImeState.English);
        stub.StubbedState = ImeState.Korean;
        stub.Refresh();
        Assert.Empty(seen);
        stub.Refresh();
        Assert.Equal(new[] { ImeState.Korean }, seen);
    }
}
