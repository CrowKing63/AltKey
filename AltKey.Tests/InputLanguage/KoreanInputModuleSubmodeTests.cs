using AltKey.Models;
using AltKey.Services;
using AltKey.Services.InputLanguage;

namespace AltKey.Tests.InputLanguage;

public class KoreanInputModuleSubmodeTests
{
    private static KoreanInputModule Build()
    {
        var input = new FakeInputService();
        var koDict = new KoreanDictionaryTestable();
        var enDict = new EnglishDictionaryTestable();
        var config = new ConfigService();
        return new KoreanInputModule(input, koDict, enDict, config);
    }

    [Fact]
    public void set_input_language_changes_state()
    {
        var module = Build();
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);

        module.SetInputLanguage(InputSubmode.QuietEnglish);

        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);
    }

    [Fact]
    public void set_input_language_same_state_is_noop()
    {
        var module = Build();
        var submodeCount = 0;
        var suggestionCount = 0;
        module.SubmodeChanged += _ => submodeCount++;
        module.SuggestionsChanged += _ => suggestionCount++;

        module.SetInputLanguage(InputSubmode.HangulJamo);

        Assert.Equal(0, submodeCount);
        Assert.Equal(0, suggestionCount);
        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
    }

    [Fact]
    public void reset_from_english_fires_submode_changed()
    {
        var module = Build();
        module.SetInputLanguage(InputSubmode.QuietEnglish);
        var submodes = new List<InputSubmode>();
        module.SubmodeChanged += s => submodes.Add(s);

        module.Reset();

        Assert.Equal(InputSubmode.HangulJamo, module.ActiveSubmode);
        Assert.Equal(new[] { InputSubmode.HangulJamo }, submodes);
    }

    [Fact]
    public void reset_from_hangul_is_noop()
    {
        var module = Build();
        var count = 0;
        module.SubmodeChanged += _ => count++;

        module.Reset();

        Assert.Equal(0, count);
    }

    [Fact]
    public void set_input_language_fires_submode_changed_and_empty_suggestions()
    {
        var module = Build();
        var submodes = new List<InputSubmode>();
        var suggestions = new List<IReadOnlyList<string>>();
        module.SubmodeChanged += s => submodes.Add(s);
        module.SuggestionsChanged += s => suggestions.Add(s);

        module.SetInputLanguage(InputSubmode.QuietEnglish);

        Assert.Equal(new[] { InputSubmode.QuietEnglish }, submodes);
        Assert.Contains(suggestions, s => s.Count == 0);
    }

    [Fact]
    public void set_input_language_updates_word_and_label()
    {
        var module = Build();
        module.SetInputLanguage(InputSubmode.QuietEnglish);

        Assert.Equal(InputSubmode.QuietEnglish, module.ActiveSubmode);
        Assert.Equal("A", module.ComposeStateLabel);
        Assert.Equal("", module.CurrentWord);
    }
}
