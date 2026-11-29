using AltKey.Services;
using Xunit;

namespace AltKey.Tests.AiLocal;

public class AiTextCaptureServiceTests
{
    private sealed class FakeWalker(IReadOnlyList<string?> levelTexts) : ITextPatternWalker
    {
        private int _depth;
        private int _selectedCalls;
        private int _moveCalls;

        public int SelectedTextCallCount => _selectedCalls;
        public int MoveToParentCallCount => _moveCalls;

        public string? SelectedText()
        {
            _selectedCalls++;
            return _depth < levelTexts.Count ? levelTexts[_depth] : null;
        }

        public bool MoveToParent()
        {
            _moveCalls++;
            _depth++;
            return _depth < levelTexts.Count;
        }
    }

    [Fact]
    public void CaptureSelectedText_returns_text_when_text_found_in_first_level()
    {
        var fake = new FakeWalker(["선택된 텍스트", null, null]);
        var service = new AiTextCaptureService(() => fake);

        Assert.Equal("선택된 텍스트", service.CaptureSelectedText());
        Assert.Equal(0, fake.MoveToParentCallCount);
    }

    [Fact]
    public void CaptureSelectedText_skips_empty_or_whitespace_levels()
    {
        var fake = new FakeWalker([null, "", "   ", "셋째 레벨", null]);
        var service = new AiTextCaptureService(() => fake);

        Assert.Equal("셋째 레벨", service.CaptureSelectedText());
    }

    [Fact]
    public void CaptureSelectedText_returns_null_when_all_levels_empty()
    {
        var fake = new FakeWalker([null, "", " ", null]);
        var service = new AiTextCaptureService(() => fake);

        Assert.Null(service.CaptureSelectedText());
    }

    [Fact]
    public void CaptureSelectedText_stops_at_max_ancestor_depth()
    {
        var levels = new string?[AiTextCaptureService.MaxAncestorDepth + 2];
        for (int i = 0; i < levels.Length; i++) levels[i] = null;
        var fake = new FakeWalker(levels);
        var service = new AiTextCaptureService(() => fake);

        Assert.Null(service.CaptureSelectedText());
        Assert.Equal(AiTextCaptureService.MaxAncestorDepth, fake.SelectedTextCallCount);
    }

    [Fact]
    public void CaptureSelectedText_returns_null_when_WalkerFactory_returns_null()
    {
        var service = new AiTextCaptureService(() => null);

        Assert.Null(service.CaptureSelectedText());
    }
}
