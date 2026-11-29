using AltKey.Models;
using AltKey.Services;
using AltKey.Services.InputLanguage;

namespace AltKey.Tests.InputLanguage;

public class AutoCompleteServiceBigramTests
{
    private static KeyContext ctxNoModifiers => new(false, false, false, InputMode.Unicode, 0);
    private static KeyContext ctxEnglish => new(false, false, false, InputMode.Unicode, 0);

    private (AutoCompleteService service, KoreanInputModule module, KoreanDictionaryTestable koDict, EnglishDictionaryTestable enDict) Build(bool enabled = true)
    {
        var input = new FakeInputService();
        var koDict = new KoreanDictionaryTestable();
        var enDict = new EnglishDictionaryTestable();
        var config = new ConfigService();
        config.Current.AutoCompleteEnabled = enabled;
        var module = new KoreanInputModule(input, koDict, enDict, config);
        var service = new AutoCompleteService(module, koDict, enDict, config, input, new StubImeStateService());
        return (service, module, koDict, enDict);
    }

    [Fact]
    public void AcceptSuggestion_shows_bigram_immediately()
    {
        var (service, module, koDict, _) = Build();

        koDict.BigramStore.Record("테스트", "추천");
        koDict.BigramStore.Record("테스트", "추가");

        TestSlotFactory.FeedSyllables(module, "테스트", ctxNoModifiers);

        (IReadOnlyList<string> list, SuggestionMode mode)? captured = null;
        service.SuggestionsChanged += (list, mode) => captured = (list, mode);

        service.AcceptSuggestion("테스트");

        Assert.NotNull(captured);
        Assert.Equal(SuggestionMode.Bigram, captured!.Value.mode);
        Assert.Contains("추천", captured.Value.list);
        Assert.Contains("추가", captured.Value.list);
    }

    [Fact]
    public void AcceptBigramSuggestion_records_pair_and_updates_context()
    {
        var (service, module, koDict, _) = Build();

        TestSlotFactory.FeedSyllables(module, "테스트", ctxNoModifiers);
        service.AcceptSuggestion("테스트");

        koDict.BigramStore.Record("테스트", "확인");

        var result = service.AcceptBigramSuggestion("확인");

        Assert.Equal("확인 ", result);
        Assert.True(koDict.BigramStore.Contains("테스트", "확인"));
    }

    [Fact]
    public void OnSeparator_after_bigram_accept_does_not_duplicate_record()
    {
        var (service, module, koDict, _) = Build();

        TestSlotFactory.FeedSyllables(module, "테스트", ctxNoModifiers);
        service.AcceptSuggestion("테스트");

        service.AcceptBigramSuggestion("확인");

        service.OnSeparator();

        Assert.Equal(1, koDict.BigramStore.NextCountFor("테스트"));
        Assert.Equal(1, koDict.BigramStore.Count);
    }

    [Fact]
    public void OnSeparator_records_bigram_frequency_exactly_once()
    {
        var (service, module, koDict, _) = Build();

        TestSlotFactory.FeedSyllables(module, "안녕", ctxNoModifiers);
        service.OnSeparator();

        TestSlotFactory.FeedSyllables(module, "하세요", ctxNoModifiers);
        service.OnSeparator();

        var nexts = koDict.BigramStore.GetNexts("안녕", "");
        Assert.Single(nexts);
        Assert.Equal(1, nexts[0].Count);
    }

    [Fact]
    public void AcceptBigramSuggestion_records_word_and_pair()
    {
        var (service, module, koDict, _) = Build();

        TestSlotFactory.FeedSyllables(module, "테스트", ctxNoModifiers);
        service.AcceptSuggestion("테스트");

        service.AcceptBigramSuggestion("확인");

        Assert.True(koDict.UserStore.Contains("확인"));
        var nexts = koDict.BigramStore.GetNexts("테스트", "");
        Assert.Single(nexts);
        Assert.Equal(1, nexts[0].Count);
    }

    [Fact]
    public void AcceptBigramSuggestion_with_learning_off_records_nothing()
    {
        var (service, module, koDict, _) = Build(enabled: false);

        TestSlotFactory.FeedSyllables(module, "테스트", ctxNoModifiers);
        service.AcceptSuggestion("테스트");
        koDict.BigramStore.Record("테스트", "확인");

        service.AcceptBigramSuggestion("확인");

        Assert.Equal(0, koDict.UserWordCount);
        var nexts = koDict.BigramStore.GetNexts("테스트", "");
        Assert.Single(nexts);
        Assert.Equal(1, nexts[0].Count);
    }
}
