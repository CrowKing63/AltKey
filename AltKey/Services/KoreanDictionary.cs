using System.IO;
using System.Reflection;
using System.Text;

namespace AltKey.Services;

public class KoreanDictionary
{
    private static readonly string Choseong19 = "ㄱㄲㄴㄷㄸㄹㅁㅂㅃㅅㅆㅇㅈㅉㅊㅋㅌㅍㅎ";
    private const string Jungseong21 = "ㅏㅐㅑㅒㅓㅔㅕㅖㅗㅘㅙㅚㅛㅜㅝㅞㅟㅠㅡㅢㅣ";
    private const string Jongseong28 = "ㄱㄲㄳㄴㄵㄶㄷㄹㄺㄻㄼㄽㄾㄿㅀㅁㅂㅄㅅㅆㅇㅈㅊㅋㅌㅍㅎ";
    private const int BigramBoost = 3;

    private static readonly Dictionary<char, string> CompatibilityJamoMap = BuildCompatibilityJamoMap();

    private readonly WordFrequencyStore _userStore;
    private readonly BigramFrequencyStore _bigramStore;
    private readonly IReadOnlyList<string> _builtIn;
    private readonly Dictionary<char, List<string>> _builtInByChoseong = new();

    public KoreanDictionary(
        Func<string, WordFrequencyStore> userStoreFactory,
        Func<string, BigramFrequencyStore> bigramStoreFactory)
    {
        _userStore = userStoreFactory("ko");
        _bigramStore = bigramStoreFactory("ko");
        _builtIn = LoadBuiltIn();
        IndexBuiltInByChoseong();
    }

    private void IndexBuiltInByChoseong()
    {
        foreach (var w in _builtIn)
        {
            if (w.Length == 0) continue;
            var first = w[0];
            if (first < 0xAC00 || first > 0xD7A3) continue;
            int choIdx = (first - 0xAC00) / (21 * 28);
            char choChar = Choseong19[choIdx];
            if (!_builtInByChoseong.TryGetValue(choChar, out var list))
            {
                list = new List<string>();
                _builtInByChoseong[choChar] = list;
            }
            list.Add(w);
        }
    }

    private static bool IsCompatibleJamoChoseong(char c)
    {
        return c >= '\u3131' && c <= '\u314E';
    }

    public IReadOnlyList<string> GetSuggestions(string prefix, int count = 20)
    {
        if (prefix.Length < 1 || count <= 0) return [];

        if (prefix.Length == 1 && IsCompatibleJamoChoseong(prefix[0]))
            return GetSuggestionsByChoseong(prefix[0], count);

        if (prefix.Length > 1 && Choseong19.Contains(prefix[^1]))
        {
            var precedingPrefix = prefix[..^1];
            return GetSuggestionsWithChoseongAfterPrefix(precedingPrefix, prefix[^1], prefix.Length, count);
        }

        var continuationPrefixes = GetContinuationPrefixes(prefix);
        var codaMove = GetCodaMovedPrefix(prefix);
        if (continuationPrefixes.Count > 1 || codaMove.HasValue
            || (prefix.Length == 1 && prefix[0] >= '\uAC00' && prefix[0] <= '\uD7A3'))
            return GetSuggestionsWithContinuations(prefix, continuationPrefixes, codaMove, count);

        var userSuggestions = _userStore.GetSuggestions(prefix, count);

        var needed = count - userSuggestions.Count;
        if (needed <= 0) return userSuggestions;

        var userSet = new HashSet<string>(userSuggestions);
        var builtInSuggestions = _builtIn
            .Where(w => w.StartsWith(prefix, StringComparison.Ordinal) && w.Length > prefix.Length
                        && !userSet.Contains(w))
            .Take(needed)
            .ToList();

        return [..userSuggestions, ..builtInSuggestions];
    }

    private IReadOnlyList<string> GetSuggestionsWithChoseongAfterPrefix(
        string precedingPrefix, char choseong, int minimumLength, int count)
    {
        var userWords = _userStore.GetSuggestionsByChoseongAfterPrefix(
            precedingPrefix, choseong, minimumLength, count);
        var result = new List<string>(userWords);
        var added = new HashSet<string>(userWords, StringComparer.Ordinal);

        foreach (var word in _builtIn)
        {
            if (word.Length <= minimumLength || word.Length <= precedingPrefix.Length
                || !word.StartsWith(precedingPrefix, StringComparison.Ordinal)) continue;

            char nextSyllable = word[precedingPrefix.Length];
            if (GetChoseong(nextSyllable) == choseong && added.Add(word))
                result.Add(word);
            if (result.Count >= count) break;
        }
        return result.Take(count).ToList();
    }

    private static char GetChoseong(char syllable)
    {
        if (syllable < '\uAC00' || syllable > '\uD7A3') return '\0';
        int index = (syllable - '\uAC00') / (21 * 28);
        return Choseong19[index];
    }

    public static bool MatchesJamoQuery(string text, string query)
    {
        if (text.Length == 0 || query.Length == 0) return false;

        string queryJamo = ToJamoSequence(query);
        if (queryJamo.Length == 0) return false;

        string textJamo = ToJamoSequence(text);
        return textJamo.StartsWith(queryJamo, StringComparison.Ordinal);
    }

    private static string ToJamoSequence(string value)
    {
        var builder = new StringBuilder(value.Length * 3);
        for (int i = 0; i < value.Length; i++)
        {
            char ch = value[i];
            if (ch >= '\uAC00' && ch <= '\uD7A3')
            {
                var nfd = ch.ToString().Normalize(NormalizationForm.FormD);
                for (int j = 0; j < nfd.Length; j++)
                    builder.Append(CompatibilityJamoMap.TryGetValue(nfd[j], out var mapped) ? mapped : nfd[j].ToString());
            }
            else
            {
                builder.Append(ch);
            }
        }
        return builder.ToString();
    }

    private static (string Prefix, char Choseong)? GetCodaMovedPrefix(string prefix)
    {
        if (prefix.Length == 0) return null;
        char lastSyllable = prefix[^1];
        if (lastSyllable < '\uAC00' || lastSyllable > '\uD7A3') return null;

        var map = CompatibilityJamoMap;
        var nfd = lastSyllable.ToString().Normalize(NormalizationForm.FormD);
        if (nfd.Length != 3 || !map.TryGetValue(nfd[0], out var choseong)
            || !map.TryGetValue(nfd[1], out var jungseong)
            || !map.TryGetValue(nfd[2], out var jongseong)
            || jongseong.Length != 1 || !Choseong19.Contains(jongseong[0]))
            return null;

        var openSyllable = CreateComposer(choseong, jungseong, null).Current;
        return openSyllable.Length == 1
            ? (prefix[..^1] + openSyllable, jongseong[0])
            : null;
    }

    private static bool MatchesContinuation(
        string word, IReadOnlyList<string> candidatePrefixes,
        (string Prefix, char Choseong)? codaMove)
    {
        if (candidatePrefixes.Any(p => word.StartsWith(p, StringComparison.Ordinal))) return true;
        if (codaMove is not { } move || !word.StartsWith(move.Prefix, StringComparison.Ordinal)
            || word.Length <= move.Prefix.Length) return false;
        return GetChoseong(word[move.Prefix.Length]) == move.Choseong;
    }

    private IReadOnlyList<string> GetSuggestionsWithContinuations(
        string prefix, IReadOnlyList<string> candidatePrefixes,
        (string Prefix, char Choseong)? codaMove, int count)
    {
        var result = new List<string>(count);
        var added = new HashSet<string>(StringComparer.Ordinal);

        foreach (var word in _userStore.GetSuggestionsForContinuations(
                     candidatePrefixes, prefix, codaMove?.Prefix, codaMove?.Choseong,
                     prefix.Length, count))
        {
            if (added.Add(word)) result.Add(word);
            if (result.Count >= count) return result;
        }

        foreach (var word in _builtIn)
        {
            if (word.StartsWith(prefix, StringComparison.Ordinal)
                && word.Length > prefix.Length && added.Add(word))
                result.Add(word);
            if (result.Count >= count) return result;
        }

        foreach (var word in _builtIn)
        {
            if (word.Length > prefix.Length && !word.StartsWith(prefix, StringComparison.Ordinal)
                && MatchesContinuation(word, candidatePrefixes, codaMove)
                && added.Add(word))
                result.Add(word);
            if (result.Count >= count) break;
        }
        return result;
    }

    private static IReadOnlyList<string> GetContinuationPrefixes(string prefix)
    {
        if (prefix.Length == 0) return [prefix];
        char lastSyllable = prefix[^1];
        if (lastSyllable < '\uAC00' || lastSyllable > '\uD7A3') return [prefix];

        var map = CompatibilityJamoMap;
        var nfd = lastSyllable.ToString().Normalize(NormalizationForm.FormD);
        if (nfd.Length < 2 || !map.TryGetValue(nfd[0], out var choseong)
            || !map.TryGetValue(nfd[1], out var jungseong))
            return [prefix];

        string? jongseong = null;
        if (nfd.Length > 2)
        {
            if (!map.TryGetValue(nfd[2], out jongseong)) return [prefix];
            if (IsCompoundJongseong(jongseong))
                return GetCompoundCodaVowelPrefixes(prefix[..^1], lastSyllable, choseong, jungseong);
        }
        var variants = new HashSet<char> { lastSyllable };
        var initial = CreateComposer(choseong, jungseong, jongseong);

        if (jongseong is null)
        {
            foreach (char vowel in Jungseong21)
            {
                var vowelComposer = CreateComposer(choseong, jungseong, null);
                vowelComposer.Feed(vowel.ToString());
                AddSingleSyllable(vowelComposer.Current, variants);
                AddCompoundCodaVariants(vowelComposer.Current, variants, map);
            }
        }
        AddCompoundCodaVariants(initial.Current, variants, map);

        string stablePrefix = prefix[..^1];
        var candidatePrefixes = new HashSet<string>(
            variants.Select(syllable => stablePrefix + syllable), StringComparer.Ordinal);
        return candidatePrefixes.ToList();
    }

    private static bool IsCompoundJongseong(string jongseong) =>
        "ㄳㄵㄶㄺㄻㄼㄽㄾㄿㅀㅄ".Contains(jongseong, StringComparison.Ordinal);

    private static IReadOnlyList<string> GetCompoundCodaVowelPrefixes(
        string stablePrefix, char currentSyllable, string choseong, string jungseong)
    {
        var prefixes = new HashSet<string>(StringComparer.Ordinal) { stablePrefix + currentSyllable };

        foreach (char firstCoda in Choseong19)
        foreach (char secondCoda in Choseong19)
        {
            var probe = CreateComposer(choseong, jungseong, null);
            probe.Feed(firstCoda.ToString());
            probe.Feed(secondCoda.ToString());
            if (!probe.Current.Equals(currentSyllable.ToString(), StringComparison.Ordinal)) continue;

            foreach (char vowel in Jungseong21)
            {
                var composer = CreateComposer(choseong, jungseong, null);
                composer.Feed(firstCoda.ToString());
                composer.Feed(secondCoda.ToString());
                composer.Feed(vowel.ToString());
                if (composer.Current.Length > 1)
                    prefixes.Add(stablePrefix + composer.Current);
            }
        }

        return prefixes.ToList();
    }

    private static HangulComposer CreateComposer(string choseong, string jungseong, string? jongseong)
    {
        var composer = new HangulComposer();
        composer.Feed(choseong);
        composer.Feed(jungseong);
        if (jongseong is not null) composer.Feed(jongseong);
        return composer;
    }

    private static void AddCompoundCodaVariants(
        string syllable, HashSet<char> variants, IReadOnlyDictionary<char, string> map)
    {
        if (syllable.Length != 1 || syllable[0] < '\uAC00' || syllable[0] > '\uD7A3') return;

        var nfd = syllable.Normalize(NormalizationForm.FormD);
        if (nfd.Length < 2 || !map.TryGetValue(nfd[0], out var cho)
            || !map.TryGetValue(nfd[1], out var jung)) return;
        string? jong = nfd.Length > 2 && map.TryGetValue(nfd[2], out var value) ? value : null;

        foreach (char consonant in Choseong19)
        {
            var composer = CreateComposer(cho, jung, jong);
            composer.Feed(consonant.ToString());
            AddSingleSyllable(composer.Current, variants);
        }
    }

    private static void AddSingleSyllable(string value, HashSet<char> variants)
    {
        if (value.Length == 1 && value[0] >= '\uAC00' && value[0] <= '\uD7A3')
            variants.Add(value[0]);
    }

    private static Dictionary<char, string> BuildCompatibilityJamoMap()
    {
        var map = new Dictionary<char, string>();
        foreach (char jamo in Choseong19 + Jungseong21 + Jongseong28)
        {
            string decomposed = jamo.ToString().Normalize(NormalizationForm.FormKD);
            if (decomposed.Length == 1) map[decomposed[0]] = jamo.ToString();
        }

        foreach (char consonant in Choseong19)
        {
            var composer = CreateComposer("ㄱ", "ㅏ", consonant.ToString());
            var decomposed = composer.Current.Normalize(NormalizationForm.FormD);
            if (decomposed.Length == 3) map[decomposed[2]] = consonant.ToString();
        }

        for (int i = 0; i < Jongseong28.Length; i++)
        {
            var consonant = Jongseong28[i].ToString();
            if (!IsCompoundJongseong(consonant)) continue;
            char syllable = (char)('\uAC00' + i + 1);
            var decomposed = syllable.ToString().Normalize(NormalizationForm.FormD);
            if (decomposed.Length == 3) map[decomposed[2]] = consonant;
        }
        return map;
    }

    private IReadOnlyList<string> GetSuggestionsByChoseong(char choseong, int count)
    {
        var result = new List<string>(count);
        var added = new HashSet<string>();

        var userWords = _userStore.GetSuggestionsByChoseong(choseong, count);
        foreach (var w in userWords)
        {
            if (added.Add(w))
                result.Add(w);
            if (result.Count >= count) return result;
        }

        if (_builtInByChoseong.TryGetValue(choseong, out var builtInList))
        {
            foreach (var w in builtInList)
            {
                if (added.Add(w))
                    result.Add(w);
                if (result.Count >= count) break;
            }
        }

        return result;
    }

    public void RecordWord(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return;

        word = word.Trim();

        if (!IsLearnableKoreanWord(word)) return;

        _userStore.RecordWord(word);
    }

    public WordFrequencyStore UserStore => _userStore;
    public BigramFrequencyStore BigramStore => _bigramStore;

    public bool TryRemoveUserWord(string word) =>
        !string.IsNullOrWhiteSpace(word) && _userStore.RemoveWord(word.Trim());

    public void RecordBigram(string prevWord, string nextWord)
    {
        if (!IsBigramEligible(prevWord) || !IsBigramEligible(nextWord)) return;
        _bigramStore.Record(prevWord.Trim(), nextWord.Trim());
    }

    private static bool IsBigramEligible(string w) =>
        !string.IsNullOrWhiteSpace(w) && IsLearnableKoreanWord(w.Trim());

    private static bool IsLearnableKoreanWord(string word)
    {
        int syllableCount = 0;
        foreach (var ch in word)
        {
            if (ch >= '\uAC00' && ch <= '\uD7A3')
                syllableCount++;
            else if (IsRawJamo(ch))
                return false;
        }
        return syllableCount >= 1;
    }

    private static bool IsRawJamo(char ch) =>
        (ch >= '\u3131' && ch <= '\u314E') || (ch >= '\u3161' && ch <= '\u3175');

    public IReadOnlyList<string> GetSuggestions(string prefix, string? prevWord, int count = 20)
    {
        var baseList = GetSuggestions(prefix, count);

        if (string.IsNullOrEmpty(prevWord)) return baseList;

        var bigramHits = _bigramStore.GetNexts(prevWord, prefix, count * 2);
        if (bigramHits.Count == 0) return baseList;

        var baseIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < baseList.Count; i++)
            baseIndex[baseList[i]] = i;

        int maxNewInserts = string.IsNullOrEmpty(prefix) ? count : count / 2;
        int newInserts = 0;

        var scored = new List<(string Word, double Score)>();
        foreach (var w in baseList)
        {
            double rank = baseList.Count - baseIndex[w];
            double boost = 0;
            foreach (var (next, c) in bigramHits)
            {
                if (next.Equals(w, StringComparison.Ordinal)) { boost = c * BigramBoost; break; }
            }
            scored.Add((w, rank + boost));
        }

        foreach (var (next, c) in bigramHits)
        {
            if (baseIndex.ContainsKey(next)) continue;
            if (newInserts >= maxNewInserts) break;
            scored.Add((next, c * BigramBoost));
            newInserts++;
        }

        return scored
            .OrderByDescending(t => t.Score)
            .ThenBy(t => t.Word, StringComparer.Ordinal)
            .Take(count)
            .Select(t => t.Word)
            .ToList();
    }

    public bool TryRemoveBigramPair(string prev, string next) =>
        _bigramStore.RemovePair(prev, next);

    public void Flush()
    {
        _userStore.Flush();
        _bigramStore.Flush();
    }

    public void ReloadUserWords() => _userStore.ReloadFromDisk();

    public void ReloadBigrams() => _bigramStore.ReloadFromDisk();

    public void ClearUserWords() => _userStore.Clear();

    public void ClearBigrams() => _bigramStore.Clear();

    private static IReadOnlyList<string> LoadBuiltIn()
    {
        var asm = Assembly.GetExecutingAssembly();
        var stream = asm.GetManifestResourceStream("AltKey.Assets.Data.ko-words.txt");
        if (stream is null) return [];
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .ToArray();
    }
}
