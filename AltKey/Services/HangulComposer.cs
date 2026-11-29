using System.Text;

namespace AltKey.Services;

public class HangulComposer
{
    static readonly string[] Choseong =
        ["ㄱ","ㄲ","ㄴ","ㄷ","ㄸ","ㄹ","ㅁ","ㅂ","ㅃ","ㅅ","ㅆ","ㅇ","ㅈ","ㅉ","ㅊ","ㅋ","ㅌ","ㅍ","ㅎ"];
    static readonly string[] Jungseong =
        ["ㅏ","ㅐ","ㅑ","ㅒ","ㅓ","ㅔ","ㅕ","ㅖ","ㅗ","ㅘ","ㅙ","ㅚ","ㅛ","ㅜ","ㅝ","ㅞ","ㅟ","ㅠ","ㅡ","ㅢ","ㅣ"];
    static readonly string[] Jongseong =
        ["","ㄱ","ㄲ","ㄳ","ㄴ","ㄵ","ㄶ","ㄷ","ㄹ","ㄺ","ㄻ","ㄼ","ㄽ","ㄾ","ㄿ","ㅀ","ㅁ","ㅂ","ㅄ","ㅅ","ㅆ","ㅇ","ㅈ","ㅊ","ㅋ","ㅌ","ㅍ","ㅎ"];

    static readonly Dictionary<(string, string), int> CompoundJongseongMap = new()
    {
        {("ㄱ","ㅅ"), 3},
        {("ㄴ","ㅈ"), 5},
        {("ㄴ","ㅎ"), 6},
        {("ㄹ","ㄱ"), 9},
        {("ㄹ","ㅁ"), 10},
        {("ㄹ","ㅂ"), 11},
        {("ㄹ","ㅅ"), 12},
        {("ㄹ","ㅌ"), 13},
        {("ㄹ","ㅍ"), 14},
        {("ㄹ","ㅎ"), 15},
        {("ㅂ","ㅅ"), 18},
    };

    static readonly Dictionary<(string, string), int> CompoundJungseong = new()
    {
        {("ㅗ","ㅏ"), 9},
        {("ㅗ","ㅐ"), 10},
        {("ㅗ","ㅣ"), 11},
        {("ㅜ","ㅓ"), 14},
        {("ㅜ","ㅔ"), 15},
        {("ㅜ","ㅣ"), 16},
        {("ㅡ","ㅣ"), 19},
    };

    static readonly Dictionary<string, int> JongToCho = new()
    {
        {"ㄱ", 0}, {"ㄲ", 1}, {"ㄴ", 2}, {"ㄷ", 3}, {"ㄹ", 5},
        {"ㅁ", 6}, {"ㅂ", 7}, {"ㅅ", 9}, {"ㅆ", 10}, {"ㅇ", 11},
        {"ㅈ", 12}, {"ㅊ", 14}, {"ㅋ", 15}, {"ㅌ", 16}, {"ㅍ", 17}, {"ㅎ", 18},
    };

    static readonly Dictionary<string, (string first, string second)> JongseongDecomposition = new()
    {
        {"ㄳ", ("ㄱ", "ㅅ")},
        {"ㄵ", ("ㄴ", "ㅈ")},
        {"ㄶ", ("ㄴ", "ㅎ")},
        {"ㄺ", ("ㄹ", "ㄱ")},
        {"ㄻ", ("ㄹ", "ㅁ")},
        {"ㄼ", ("ㄹ", "ㅂ")},
        {"ㄽ", ("ㄹ", "ㅅ")},
        {"ㄾ", ("ㄹ", "ㅌ")},
        {"ㄿ", ("ㄹ", "ㅍ")},
        {"ㅀ", ("ㄹ", "ㅎ")},
        {"ㅄ", ("ㅂ", "ㅅ")},
    };

    private string _completed = "";
    private int? _choseongIdx;
    private int? _jungseongIdx;
    private int? _jongseongIdx;

    public string Current => _completed + ComposeCurrentSyllable();

    public bool HasComposition => _choseongIdx.HasValue || _jungseongIdx.HasValue || _jongseongIdx.HasValue;

    public int CompletedLength => _completed.Length;

    public int CompositionDepth
    {
        get
        {
            if (_jongseongIdx.HasValue) return 3;
            if (_jungseongIdx.HasValue) return 2;
            if (_choseongIdx.HasValue) return 1;
            return 0;
        }
    }

    public int TotalBackspaceCount => _completed.Length + GetCurrentCompositionBackspaceCount();

    private int GetCurrentCompositionBackspaceCount()
    {
        int count = 0;
        if (_choseongIdx.HasValue) count++;
        if (_jungseongIdx.HasValue) count++;
        if (_jongseongIdx.HasValue) count++;
        return count;
    }

    public void Feed(string jamo)
    {
        if (string.IsNullOrEmpty(jamo)) return;

        int choIdx = Array.IndexOf(Choseong, jamo);
        int jungIdx = Array.IndexOf(Jungseong, jamo);

        if (choIdx >= 0)
            FeedChoseong(choIdx, jamo);
        else if (jungIdx >= 0)
            FeedJungseong(jungIdx, jamo);
        else
        {
            FinalizeCurrent();
            _completed += jamo;
        }
    }

    public void Backspace()
    {
        if (_jongseongIdx.HasValue)
        {
            string jongJamo = Jongseong[_jongseongIdx.Value];
            if (JongseongDecomposition.TryGetValue(jongJamo, out var parts))
            {
                _jongseongIdx = Array.IndexOf(Jongseong, parts.first);
            }
            else
            {
                _jongseongIdx = null;
            }
            return;
        }
        if (_jungseongIdx.HasValue)
        {
            string jungJamo = Jungseong[_jungseongIdx.Value];
            foreach (var ((first, second), idx) in CompoundJungseong)
            {
                if (idx == _jungseongIdx.Value)
                {
                    _jungseongIdx = Array.IndexOf(Jungseong, first);
                    return;
                }
            }
            _jungseongIdx = null;
            return;
        }
        if (_choseongIdx.HasValue)
        {
            _choseongIdx = null;
            return;
        }

        if (_completed.Length > 0)
        {
            _completed = _completed[..^1];
        }
    }

    public void Reset()
    {
        _completed = "";
        _choseongIdx = null;
        _jungseongIdx = null;
        _jongseongIdx = null;
    }


    private void FeedChoseong(int choIdx, string jamo)
    {
        if (!_jungseongIdx.HasValue)
        {
            if (!_choseongIdx.HasValue)
            {
                _choseongIdx = choIdx;
            }
            else
            {
                FinalizeCurrent();
                _choseongIdx = choIdx;
            }
        }
        else if (!_jongseongIdx.HasValue)
        {
            if (IsJongseongCompatible(jamo))
            {
                _jongseongIdx = Array.IndexOf(Jongseong, jamo);
            }
            else
            {
                FinalizeCurrent();
                _choseongIdx = choIdx;
            }
        }
        else
        {
            string currentJong = Jongseong[_jongseongIdx.Value];
            if (CompoundJongseongMap.TryGetValue((currentJong, jamo), out var compoundIdx))
            {
                _jongseongIdx = compoundIdx;
            }
            else
            {
                FinalizeCurrent();
                _choseongIdx = choIdx;
            }
        }
    }

    private void FeedJungseong(int jungIdx, string jamo)
    {
        if (!_jungseongIdx.HasValue)
        {
            if (!_choseongIdx.HasValue)
            {
                FinalizeCurrent();
                _completed += jamo;
            }
            else
            {
                _jungseongIdx = jungIdx;
            }
        }
        else if (!_jongseongIdx.HasValue)
        {
            string prevJung = Jungseong[_jungseongIdx.Value];
            if (CompoundJungseong.TryGetValue((prevJung, jamo), out var compoundIdx))
            {
                _jungseongIdx = compoundIdx;
            }
            else
            {
                FinalizeCurrent();
                _jungseongIdx = jungIdx;
            }
        }
        else
        {
            string jongJamo = Jongseong[_jongseongIdx.Value];

            if (JongseongDecomposition.TryGetValue(jongJamo, out var parts))
            {
                int? firstJongIdx = Array.IndexOf(Jongseong, parts.first) is int fi and > 0 ? fi : null;
                int? newChoIdx = JongToCho.TryGetValue(parts.second, out var pci) ? pci : (int?)null;

                _jongseongIdx = firstJongIdx;
                FinalizeCurrent();
                _choseongIdx = newChoIdx;
                _jungseongIdx = jungIdx;
            }
            else if (JongToCho.TryGetValue(jongJamo, out var newChoIdx))
            {
                _jongseongIdx = null;
                FinalizeCurrent();
                _choseongIdx = newChoIdx;
                _jungseongIdx = jungIdx;
            }
            else
            {
                FinalizeCurrent();
                _jungseongIdx = jungIdx;
            }
        }
    }

    private bool IsJongseongCompatible(string jamo)
    {
        return Array.IndexOf(Jongseong, jamo) > 0;
    }

    private void FinalizeCurrent()
    {
        string syllable = ComposeCurrentSyllable();
        if (syllable.Length > 0)
        {
            _completed += syllable;
        }
        _choseongIdx = null;
        _jungseongIdx = null;
        _jongseongIdx = null;
    }

    private string ComposeCurrentSyllable()
    {
        if (_choseongIdx.HasValue && _jungseongIdx.HasValue)
        {
            int cho = _choseongIdx.Value;
            int jung = _jungseongIdx.Value;
            int jong = _jongseongIdx ?? 0;
            char ch = (char)(0xAC00 + (cho * 21 + jung) * 28 + jong);
            return ch.ToString();
        }
        if (_choseongIdx.HasValue)
            return Choseong[_choseongIdx.Value];
        if (_jungseongIdx.HasValue)
            return Jungseong[_jungseongIdx.Value];
        return "";
    }
}