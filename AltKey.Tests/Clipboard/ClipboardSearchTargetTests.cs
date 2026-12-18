using AltKey.Services;
using AltKey.Services.InputLanguage;
using AltKey.Tests.InputLanguage;
using Xunit;

namespace AltKey.Tests.Clipboard;

public class ClipboardSearchTargetTests
{
    private static AutoCompleteService Build()
    {
        var input = new FakeInputService { Mode = InputMode.VirtualKey };
        var ko = new KoreanDictionaryTestable();
        var en = new EnglishDictionaryTestable();
        var config = new ConfigService();
        var module = new KoreanInputModule(input, ko, en, config);
        return new AutoCompleteService(module, ko, en, config, input, new StubImeStateService());
    }

    [Fact]
    public void 검색_대상_마크는_시퀀스_일치까지_유지된다()
    {
        var service = Build();
        service.MarkClipboardSearchFocused(7);

        Assert.True(service.IsClipboardSearchTarget(7));
        Assert.False(service.IsClipboardSearchTarget(8));
    }

    [Fact]
    public void 세션_종료_후에는_검색_대상이_아니다()
    {
        var service = Build();
        service.MarkClipboardSearchFocused(7);
        service.EndClipboardSearchSession();

        Assert.False(service.IsClipboardSearchTarget(7));
    }

    [Fact]
    public void 검색_마크가_패드_대상을_무효화한다()
    {
        var service = Build();
        service.MarkScratchPadFocused(5);
        service.MarkClipboardSearchFocused(5);

        Assert.False(service.IsScratchPadTarget(5));
        Assert.True(service.IsClipboardSearchTarget(5));
    }

    [Fact]
    public void 패드_마크가_검색_대상을_무효화한다()
    {
        var service = Build();
        service.MarkClipboardSearchFocused(5);
        service.MarkScratchPadFocused(5);

        Assert.True(service.IsScratchPadTarget(5));
        Assert.False(service.IsClipboardSearchTarget(5));
    }

    [Fact]
    public void 패드_세션_종료는_검색_대상을_유지한다()
    {
        var service = Build();
        service.MarkClipboardSearchFocused(5);
        service.EndScratchPadSession();

        Assert.True(service.IsClipboardSearchTarget(5));
    }

    [Fact]
    public void 검색_세션_종료는_패드_대상을_유지한다()
    {
        var service = Build();
        service.MarkScratchPadFocused(5);
        service.EndClipboardSearchSession();

        Assert.True(service.IsScratchPadTarget(5));
    }

    [Fact]
    public void 시퀀스_변경_마크는_이전_문맥의_조합을_취소한다()
    {
        var service = Build();
        service.OnKey(TestSlotFactory.Jamo("ㄱ"), new KeyContext(false, false, false, InputMode.VirtualKey, 0));
        service.OnKey(TestSlotFactory.Jamo("ㅏ"), new KeyContext(false, false, false, InputMode.VirtualKey, 0));
        Assert.Equal("가", service.CurrentWord);

        service.MarkClipboardSearchFocused(7);

        Assert.Equal("", service.CurrentWord);
    }

    [Fact]
    public void 동일_시퀀스_재마크는_조합을_유지한다()
    {
        var service = Build();
        service.MarkClipboardSearchFocused(7);
        service.OnKey(TestSlotFactory.Jamo("ㄱ"), new KeyContext(false, false, false, InputMode.Unicode, 0));
        service.OnKey(TestSlotFactory.Jamo("ㅏ"), new KeyContext(false, false, false, InputMode.Unicode, 0));
        Assert.Equal("가", service.CurrentWord);

        service.MarkClipboardSearchFocused(7);

        Assert.Equal("가", service.CurrentWord);
    }
}