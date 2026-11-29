using AltKey.Models;
using AltKey.Services;
using AltKey.Services.InputLanguage;
using System.Linq;

namespace AltKey.Tests.InputLanguage;

public class KoreanInputModuleBigramBugTests : KoreanInputModuleTestBase
{
    [Fact]
    public void Enter_after_AcceptSuggestion_clears_bigram_context_for_recording()
    {
        var (module, _, koDict, _) = TestSlotFactory.CreateModuleWithBothDicts();

        TestSlotFactory.FeedSyllables(module, "그럼에도", ctxNoModifiers);
        module.OnSeparator();
        TestSlotFactory.FeedSyllables(module, "불구하고", ctxNoModifiers);
        module.OnSeparator();
        Assert.True(koDict.BigramStore.Contains("그럼에도", "불구하고"));

        TestSlotFactory.FeedSyllables(module, "그럼에도", ctxNoModifiers);
        module.AcceptSuggestion("불구하고");

        var enterSlot = TestSlotFactory.Symbol("enter", "enter", VirtualKeyCode.VK_RETURN);
        module.HandleKey(enterSlot, ctxNoModifiers);

        TestSlotFactory.FeedSyllables(module, "그럼에도", ctxNoModifiers);
        module.OnSeparator();

        Assert.False(koDict.BigramStore.Contains("불구하고", "그럼에도"));
    }

    [Fact]
    public void Tab_after_word_clears_bigram_context()
    {
        var (module, _, koDict, _) = TestSlotFactory.CreateModuleWithBothDicts();

        TestSlotFactory.FeedSyllables(module, "단어1", ctxNoModifiers);
        
        var tabSlot = TestSlotFactory.Symbol("tab", "tab", VirtualKeyCode.VK_TAB);
        module.HandleKey(tabSlot, ctxNoModifiers);

        TestSlotFactory.FeedSyllables(module, "단어2", ctxNoModifiers);
        module.OnSeparator();

        Assert.False(koDict.BigramStore.Contains("단어1", "단어2"));
    }

    [Fact]
    public void Period_after_word_clears_bigram_context()
    {
        var (module, _, koDict, _) = TestSlotFactory.CreateModuleWithBothDicts();

        TestSlotFactory.FeedSyllables(module, "단어1", ctxNoModifiers);
        
        var periodSlot = TestSlotFactory.Symbol(".", ".", VirtualKeyCode.VK_OEM_PERIOD);
        module.HandleKey(periodSlot, ctxNoModifiers);

        TestSlotFactory.FeedSyllables(module, "단어2", ctxNoModifiers);
        module.OnSeparator();

        Assert.False(koDict.BigramStore.Contains("단어1", "단어2"));
    }
}
