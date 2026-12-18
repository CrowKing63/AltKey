using AltKey.ViewModels;
using Xunit;

namespace AltKey.Tests.Clipboard;

public class ClipboardViewModelSearchTests
{
    [Fact]
    public void 빈_검색어는_전체를_통과시킨다()
    {
        Assert.True(ClipboardViewModel.MatchesQuery("아무 텍스트", ""));
        Assert.True(ClipboardViewModel.MatchesQuery("아무 텍스트", "   "));
    }

    [Fact]
    public void 대소문자를_무시하는_부분_일치()
    {
        Assert.True(ClipboardViewModel.MatchesQuery("Hello World", "world"));
        Assert.True(ClipboardViewModel.MatchesQuery("hello", "HELLO"));
    }

    [Fact]
    public void 한글_부분_일치()
    {
        Assert.True(ClipboardViewModel.MatchesQuery("오늘 산책 가기", "산책"));
        Assert.False(ClipboardViewModel.MatchesQuery("오늘 날씨", "산책"));
    }

    [Fact]
    public void 검색어가_텍스트보다_길면_불일치()
    {
        Assert.False(ClipboardViewModel.MatchesQuery("abc", "abcdef"));
    }

    [Fact]
    public void 검색어_양옆_공백은_잘라낸다()
    {
        Assert.True(ClipboardViewModel.MatchesQuery("AltKey 패치", "  패치 "));
    }

    [Fact]
    public void 단일_자모_query는_첫_음절_초성과_일치한다()
    {
        Assert.True(ClipboardViewModel.MatchesQuery("간다", "ㄱ"));
        Assert.False(ClipboardViewModel.MatchesQuery("간다", "ㄴ"));
    }

    [Fact]
    public void 첫_음절이_아닌_위치는_초성_매칭_범위_외이다()
    {
        Assert.False(ClipboardViewModel.MatchesQuery("오늘 가나다", "ㄱ"));
    }

    [Fact]
    public void 음절_plus_자모_query는_다음_음절_초성과_일치한다()
    {
        Assert.True(ClipboardViewModel.MatchesQuery("가나다", "가ㄴ"));
        Assert.False(ClipboardViewModel.MatchesQuery("가나다", "가ㅁ"));
        Assert.False(ClipboardViewModel.MatchesQuery("가", "가ㄴ"));
    }

    [Fact]
    public void 자모_복수_query는_딕셔너리와_동일하게_불일치한다()
    {
        Assert.False(ClipboardViewModel.MatchesQuery("간다", "ㄱㄴ"));
    }

    [Fact]
    public void 영문_텍스트는_부분_일치를_유지한다()
    {
        Assert.False(ClipboardViewModel.MatchesQuery("abc", "ㄱ"));
        Assert.True(ClipboardViewModel.MatchesQuery("Hello World", "world"));
    }

    [Fact]
    public void 원자모_포함_텍스트는_Contains_경로로_매칭된다()
    {
        Assert.True(ClipboardViewModel.MatchesQuery("ㄱㅏ", "ㄱ"));
    }

    [Fact]
    public void 초성_중성_성분_일치는_해체_정규화로_매칭된다()
    {
        Assert.True(ClipboardViewModel.MatchesQuery("강산", "가"));
        Assert.True(ClipboardViewModel.MatchesQuery("강산", "ㄱㅏ"));
        Assert.True(ClipboardViewModel.MatchesQuery("간다", "가"));
        Assert.False(ClipboardViewModel.MatchesQuery("나물", "가"));
        Assert.False(ClipboardViewModel.MatchesQuery("강산", "ㅏ"));
    }

    [Fact]
    public void 조립_음절과_원자모_쿼리는_동일하게_매칭된다()
    {
        Assert.True(ClipboardViewModel.MatchesQuery("닭", "ㄷㅏ"));
        Assert.True(ClipboardViewModel.MatchesQuery("닭", "닭"));
    }
}