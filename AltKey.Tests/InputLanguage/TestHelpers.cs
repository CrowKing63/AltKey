using AltKey.Models;
using AltKey.Platform;
using AltKey.Services;
using AltKey.Services.InputLanguage;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace AltKey.Tests.InputLanguage;

public sealed class FakeInputService : InputService
{
    public ConcurrentBag<string> SentUnicodes { get; } = new();
    public ConcurrentBag<(int prevLen, string next)> AtomicReplaces { get; } = new();
    public List<VirtualKeyCode> KeyPresses { get; } = new();
    public List<int> BackspaceCounts { get; } = new();

    public override void SendUnicode(string text) => SentUnicodes.Add(text);

    public override void SendAtomicReplace(int prevLen, string next) =>
        SendAtomicReplace(prevLen, next, next.Length);

    public override void SendAtomicReplace(int prevLen, string next, int fullNewLength)
    {
        AtomicReplaces.Add((prevLen, next));
        TrackedOnScreenLength = fullNewLength;
    }

    public override void SendKeyPress(VirtualKeyCode vk) => KeyPresses.Add(vk);

    public override InputMode Mode { get; set; } = InputMode.VirtualKey;

    public override void SendBackspace(int count) => BackspaceCounts.Add(count);

    public IntPtr ForegroundHwnd { get; set; } = new(1234);
    public override IntPtr GetForegroundHwnd() => ForegroundHwnd;

    public void FireComboWillBeSent(IReadOnlyList<VirtualKeyCode> keys) => ComboWillBeSent?.Invoke(keys);
}

internal sealed class WordFrequencyStoreInMemory : WordFrequencyStore
{
    private readonly Dictionary<string, int> _freq = new();
    public int UserWordCount => _freq.Count;

    public WordFrequencyStoreInMemory() : base("test") { }

    public override IReadOnlyList<string> GetSuggestions(string prefix, int count = 5)
    {
        if (string.IsNullOrEmpty(prefix)) return [];
        return _freq
            .Where(kv => kv.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                         && kv.Key.Length > prefix.Length)
            .OrderByDescending(kv => kv.Value)
            .Take(count)
            .Select(kv => kv.Key)
            .ToList();
    }

    public override IReadOnlyList<string> GetSuggestionsByPrefixes(
        IReadOnlyCollection<string> prefixes, int minimumLength, int count = 5)
    {
        return _freq
            .Where(kv => kv.Key.Length > minimumLength
                         && prefixes.Any(prefix => kv.Key.StartsWith(prefix, StringComparison.Ordinal)))
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key, StringComparer.Ordinal)
            .Take(count)
            .Select(kv => kv.Key)
            .ToList();
    }

    public override IReadOnlyList<string> GetSuggestionsForContinuations(
        IReadOnlyCollection<string> prefixes, string exactPrefix, string? codaMovedPrefix,
        char? codaMovedChoseong, int minimumLength, int count = 5)
    {
        return _freq
            .Where(kv => (kv.Key.Length > minimumLength
                          || (exactPrefix.Length == 1
                              && exactPrefix[0] >= '\uAC00' && exactPrefix[0] <= '\uD7A3'
                              && kv.Key == exactPrefix))
                         && (prefixes.Any(prefix => kv.Key.StartsWith(prefix, StringComparison.Ordinal))
                             || (codaMovedPrefix is not null && codaMovedChoseong.HasValue
                                 && kv.Key.Length > codaMovedPrefix.Length
                                 && kv.Key.StartsWith(codaMovedPrefix, StringComparison.Ordinal)
                                 && kv.Key[codaMovedPrefix.Length] >= '\uAC00'
                                 && kv.Key[codaMovedPrefix.Length] <= '\uD7A3'
                                 && GetChoseongChar(kv.Key[codaMovedPrefix.Length]) == codaMovedChoseong.Value)))
            .OrderByDescending(kv => kv.Value)
            .ThenByDescending(kv => kv.Key.StartsWith(exactPrefix, StringComparison.Ordinal))
            .ThenBy(kv => kv.Key, StringComparer.Ordinal)
            .Take(count)
            .Select(kv => kv.Key)
            .ToList();
    }

    public override IReadOnlyList<string> GetSuggestionsByChoseongAfterPrefix(
        string prefix, char choseong, int minimumLength, int count = 5)
    {
        return _freq
            .Where(kv => kv.Key.Length > minimumLength
                         && kv.Key.StartsWith(prefix, StringComparison.Ordinal)
                         && kv.Key.Length > prefix.Length
                         && kv.Key[prefix.Length] >= '\uAC00' && kv.Key[prefix.Length] <= '\uD7A3'
                         && GetChoseongChar(kv.Key[prefix.Length]) == choseong)
            .OrderByDescending(kv => kv.Value)
            .ThenBy(kv => kv.Key, StringComparer.Ordinal)
            .Take(count)
            .Select(kv => kv.Key)
            .ToList();
    }

    public override bool Contains(string word) => _freq.ContainsKey(word);

    public override bool RemoveWord(string word) => _freq.Remove(word);

    public override IReadOnlyList<string> GetSuggestionsByChoseong(char choseong, int count = 5)
    {
        return _freq
            .Where(kv => kv.Key.Length > 0
                         && kv.Key[0] >= '\uAC00' && kv.Key[0] <= '\uD7A3'
                         && GetChoseongChar(kv.Key[0]) == choseong)
            .OrderByDescending(kv => kv.Value)
            .Take(count)
            .Select(kv => kv.Key)
            .ToList();
    }


    private static char GetChoseongChar(char syllable)
    {
        const string ch = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
        int idx = (syllable - 0xAC00) / (21 * 28);
        return ch[idx];
    }

    public override void RecordWord(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return;
        word = word.Trim();
        if (word.Length == 0) return;
        _freq[word] = (_freq.TryGetValue(word, out var c) ? c : 0) + 1;
    }
}

public sealed class KoreanDictionaryTestable : KoreanDictionary
{
    private readonly WordFrequencyStoreInMemory _store;
    public int UserWordCount => _store.UserWordCount;

    public KoreanDictionaryTestable()
        : base(lang => CreateStore(lang), _ => CreateIsolatedBigramStore(out var dir))
    {
        _store = s_lastCreated!;
    }

    private static WordFrequencyStoreInMemory? s_lastCreated;
    private static WordFrequencyStore CreateStore(string lang)
    {
        s_lastCreated = new WordFrequencyStoreInMemory();
        return s_lastCreated;
    }

    private static BigramFrequencyStore CreateIsolatedBigramStore(out string dir)
    {
        dir = Directory.CreateTempSubdirectory("altkey-test-ko-bigram-").FullName;
        return new BigramFrequencyStore(dir, "ko");
    }
}

public sealed class EnglishDictionaryTestable : EnglishDictionary
{
    public EnglishDictionaryTestable()
        : base(_ => new WordFrequencyStoreInMemory(), _ => new BigramFrequencyStore(
            Directory.CreateTempSubdirectory("altkey-test-en-bigram-").FullName, "en"))
    { }
}

internal static class TestSlotFactory
{
    public static KeySlot Jamo(string label, string? shiftLabel = null, VirtualKeyCode vk = VirtualKeyCode.VK_A) =>
        new(Label: label, ShiftLabel: shiftLabel, Action: new SendKeyAction(vk.ToString()));

    public static KeySlot English(string label, string? shiftLabel = null, VirtualKeyCode vk = VirtualKeyCode.VK_A) =>
        new(Label: label, ShiftLabel: shiftLabel, Action: new SendKeyAction(vk.ToString()), EnglishLabel: label.ToLowerInvariant(), EnglishShiftLabel: shiftLabel?.ToLowerInvariant());

    public static KeySlot Number(string label, string? shiftLabel = null, VirtualKeyCode vk = VirtualKeyCode.VK_0) =>
        new(Label: label, ShiftLabel: shiftLabel, Action: new SendKeyAction(vk.ToString()), EnglishLabel: label, EnglishShiftLabel: shiftLabel);

    public static KeySlot Symbol(string label, string? shiftLabel = null, VirtualKeyCode vk = VirtualKeyCode.VK_OEM_MINUS) =>
        new(Label: label, ShiftLabel: shiftLabel, Action: new SendKeyAction(vk.ToString()), EnglishLabel: label, EnglishShiftLabel: shiftLabel);

    public static KeySlot Backspace() =>
        new(Label: "⌫", ShiftLabel: null, Action: new SendKeyAction(VirtualKeyCode.VK_BACK.ToString()));

    public static KeySlot Paste() =>
        new(Label: "Paste", ShiftLabel: null, Action: new SendComboAction(["VK_CONTROL", "VK_V"]));

    internal static (KoreanInputModule module, FakeInputService input, KoreanDictionaryTestable dict) CreateModuleWithInput(
        bool autoCompleteEnabled = true)
    {
        var input = new FakeInputService();
        var koDict = new KoreanDictionaryTestable();
        var enDict = new EnglishDictionaryTestable();
        var config = new ConfigService();
        config.Current.AutoCompleteEnabled = autoCompleteEnabled;
        var module = new KoreanInputModule(input, koDict, enDict, config);
        return (module, input, koDict);
    }

    internal static (KoreanInputModule module, FakeInputService input, KoreanDictionaryTestable koDict, EnglishDictionaryTestable enDict) CreateModuleWithBothDicts(
        bool autoCompleteEnabled = true)
    {
        var input = new FakeInputService();
        var koDict = new KoreanDictionaryTestable();
        var enDict = new EnglishDictionaryTestable();
        var config = new ConfigService();
        config.Current.AutoCompleteEnabled = autoCompleteEnabled;
        var module = new KoreanInputModule(input, koDict, enDict, config);
        return (module, input, koDict, enDict);
    }

    internal static void FeedSyllables(KoreanInputModule module, string text, KeyContext ctx)
    {
        foreach (char syllable in text)
        {
            if (syllable < '\uAC00' || syllable > '\uD7A3')
            {
                var directSlot = Jamo(syllable.ToString(), null, (VirtualKeyCode)(0x41 + syllable % 26));
                module.HandleKey(directSlot, ctx);
                continue;
            }

            int offset = syllable - '\uAC00';
            int choIdx = offset / (21 * 28);
            int jungIdx = (offset % (21 * 28)) / 28;
            int jongIdx = offset % 28;

            const string choseong = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
            const string jungseong = "ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ";
            const string jongseong = "\0ㄱㄲㄳㄴㄵㄶㄷㄹㄺㄻㄼㄽㄾㄿㅀㅁㅂㅄㅅㅆㅇㅈㅊㅋㅌㅍㅎ";

            VirtualKeyCode baseVk = (VirtualKeyCode)(0x41 + (choIdx * 7 + jungIdx) % 26);

            module.HandleKey(Jamo(choseong[choIdx].ToString(), null, baseVk), ctx);

            VirtualKeyCode jungVk = (VirtualKeyCode)(0x42 + (choIdx * 7 + jungIdx) % 26);
            module.HandleKey(Jamo(jungseong[jungIdx].ToString(), null, jungVk), ctx);

            if (jongIdx > 0)
            {
                VirtualKeyCode jongVk = (VirtualKeyCode)(0x43 + (choIdx * 7 + jungIdx + jongIdx) % 26);
                module.HandleKey(Jamo(jongseong[jongIdx].ToString(), null, jongVk), ctx);
            }
        }
    }

    internal static void FeedEnglish(KoreanInputModule module, string text, KeyContext ctx)
    {
        foreach (char ch in text)
        {
            var vk = (VirtualKeyCode)(0x41 + (char.ToUpperInvariant(ch) - 'A'));
            var slot = English(ch.ToString(), null, vk);
            module.HandleKey(slot, ctx);
        }
    }

    public sealed class TrackingInputService : InputService
    {
        public List<VirtualKeyCode> KeyDowns { get; } = [];
        public List<VirtualKeyCode> KeyUps { get; } = [];
        public List<VirtualKeyCode> KeyPresses { get; } = [];
        public List<string> ReleaseAllReasons { get; } = [];
        public List<string> ReleaseHighRiskReasons { get; } = [];
        public List<string> ReleaseHeldReasons { get; } = [];
        public ProcessStartInfo? LastStartedProcess { get; private set; }

        public override void SendKeyDown(VirtualKeyCode vk) => KeyDowns.Add(vk);

        public override void SendKeyUp(VirtualKeyCode vk) => KeyUps.Add(vk);

        public override void SendKeyPress(VirtualKeyCode vk) => KeyPresses.Add(vk);

    public override InputMode Mode { get; set; } = InputMode.VirtualKey;

        public override void ReleaseAllModifiers(string reason = "manual")
        {
            ReleaseAllReasons.Add(reason);
            base.ReleaseAllModifiers(reason);
        }

        public override void ReleaseHighRiskModifiers(string reason)
        {
            ReleaseHighRiskReasons.Add(reason);
            base.ReleaseHighRiskModifiers(reason);
        }

        public override void ReleaseAllHeldKeys(string reason = "manual")
        {
            ReleaseHeldReasons.Add(reason);
            base.ReleaseAllHeldKeys(reason);
        }

        protected override void StartProcess(ProcessStartInfo psi)
        {
            LastStartedProcess = psi;
        }
    }

    public sealed class CapturingInputService : InputService
    {
        public List<Win32.INPUT[]> Dispatches { get; } = [];

        internal override void DispatchInput(Win32.INPUT[] inputs)
        {
            Dispatches.Add(inputs.ToArray());
        }

        public Win32.INPUT[] LastDispatch => Dispatches.Last();
    }
}

public sealed class StubImeStateService : ImeStateService
{
    public ImeState StubbedState { get; set; } = ImeState.Unknown;

    protected override int RefreshThrottleMilliseconds => 0;

    protected override int StabilityMatchesRequired => 1;

    protected override bool IsOwnProcessForeground() => false;

    public override ImeState QueryForegroundImeState() => StubbedState;
}

public sealed class SequenceImeStateService : ImeStateService
{
    private readonly List<ImeState> _states;
    private int _i;

    public SequenceImeStateService(params ImeState[] states)
    {
        _states = new List<ImeState>(states);
    }

    protected override int RefreshThrottleMilliseconds => 0;

    protected override bool IsOwnProcessForeground() => false;

    public override ImeState QueryForegroundImeState() =>
        _i < _states.Count ? _states[_i++] : _states[^1];
}
