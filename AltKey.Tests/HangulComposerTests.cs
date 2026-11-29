using AltKey.Services;

namespace AltKey.Tests;

public class HangulComposerTests
{
    [Fact]
    public void Feed_SingleChoseong_ReturnsChoseong()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄱ");
        Assert.Equal("ㄱ", composer.Current);
    }

    [Fact]
    public void Feed_ChoseongJungseong_ComposesSyllable()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄱ");
        composer.Feed("ㅏ");
        Assert.Equal("가", composer.Current);
    }

    [Fact]
    public void Feed_FullSyllable_WithJongseong()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄱ");
        composer.Feed("ㅏ");
        composer.Feed("ㄴ");
        Assert.Equal("간", composer.Current);
    }

    [Fact]
    public void Feed_JongseongBecomesChoseong_WhenVowelFollows()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄱ"); composer.Feed("ㅏ");
        composer.Feed("ㄴ");
        composer.Feed("ㅏ");
        Assert.Equal("가나", composer.Current);
    }

    [Fact]
    public void Feed_Ssangieung_DoubleConsonant()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄲ");
        composer.Feed("ㅏ");
        Assert.Equal("까", composer.Current);
    }

    [Fact]
    public void Feed_CompoundJungseong_OA()
    {
        var composer = new HangulComposer();
        composer.Feed("ㅎ");
        composer.Feed("ㅗ");
        composer.Feed("ㅏ");
        Assert.Equal("화", composer.Current);
    }

    [Fact]
    public void Feed_CompoundJungseong_U_EO()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄴ");
        composer.Feed("ㅜ");
        composer.Feed("ㅓ");
        Assert.Equal("눠", composer.Current);
    }

    [Fact]
    public void Feed_CompoundJungseong_EUI()
    {
        var composer = new HangulComposer();
        composer.Feed("ㅇ");
        composer.Feed("ㅡ");
        composer.Feed("ㅣ");
        Assert.Equal("의", composer.Current);
    }

    [Fact]
    public void Backspace_RemoveJongseong()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄱ"); composer.Feed("ㅏ"); composer.Feed("ㄴ");
        Assert.Equal("간", composer.Current);
        composer.Backspace();
        Assert.Equal("가", composer.Current);
    }

    [Fact]
    public void Backspace_RemoveJungseong()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄱ"); composer.Feed("ㅏ");
        Assert.Equal("가", composer.Current);
        composer.Backspace();
        Assert.Equal("ㄱ", composer.Current);
    }

    [Fact]
    public void Backspace_FromChoseong()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄱ");
        composer.Backspace();
        Assert.Equal("", composer.Current);
    }

    [Fact]
    public void Backspace_RemoveCompletedSyllable_WhenNoComposition()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄱ"); composer.Feed("ㅏ");
        composer.Feed("ㄸ");
        Assert.Equal("가ㄸ", composer.Current);
        composer.Backspace();
        Assert.Equal("가", composer.Current);
        composer.Backspace();
        Assert.Equal("", composer.Current);
    }

    [Fact]
    public void Backspace_HwasaScenario_EmptyFieldAfter3Backspaces()
    {
        var composer = new HangulComposer();
        composer.Feed("ㅎ"); composer.Feed("ㅗ"); composer.Feed("ㅏ");
        composer.Feed("ㅅ"); composer.Feed("ㅏ");
        Assert.Equal("화사", composer.Current);
        composer.Backspace();
        Assert.Equal("화ㅅ", composer.Current);
        composer.Backspace();
        Assert.Equal("화", composer.Current);
        composer.Backspace();
        Assert.Equal("", composer.Current);
    }

    [Fact]
    public void Reset_ClearsAll()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄱ"); composer.Feed("ㅏ");
        composer.Reset();
        Assert.Equal("", composer.Current);
    }

    [Fact]
    public void Feed_ConsonantAfterSyllable_Jongseong()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄴ"); composer.Feed("ㅏ"); composer.Feed("ㄱ");
        Assert.Equal("낙", composer.Current);
    }

    [Fact]
    public void Feed_ConsonantAfterJongseong_NewChoseong()
    {
        var composer = new HangulComposer();
        composer.Feed("ㅎ"); composer.Feed("ㅏ"); composer.Feed("ㄴ");
        Assert.Equal("한", composer.Current);
        composer.Feed("ㄱ");
        Assert.Equal("한ㄱ", composer.Current);
        composer.Feed("ㅡ");
        Assert.Equal("한그", composer.Current);
        composer.Feed("ㄹ");
        Assert.Equal("한글", composer.Current);
    }

    [Fact]
    public void Feed_CompoundJongseong_Formation()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄷ"); composer.Feed("ㅏ"); composer.Feed("ㄹ");
        Assert.Equal("달", composer.Current);
        composer.Feed("ㄱ");
        Assert.Equal("닭", composer.Current);
    }

    [Fact]
    public void Feed_CompoundJongseong_Split_WithVowel()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄷ"); composer.Feed("ㅏ"); composer.Feed("ㄹ"); composer.Feed("ㄱ");
        Assert.Equal("닭", composer.Current);
        composer.Feed("ㅣ");
        Assert.Equal("달기", composer.Current);
    }

    [Fact]
    public void Feed_TwoConsonantsInARow()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄴ"); composer.Feed("ㄱ");
        Assert.Equal("ㄴㄱ", composer.Current);
    }

    [Fact]
    public void Feed_StandaloneVowel()
    {
        var composer = new HangulComposer();
        composer.Feed("ㅏ");
        Assert.Equal("ㅏ", composer.Current);
    }

    [Fact]
    public void HasComposition_ReturnsTrue_WhenComposing()
    {
        var composer = new HangulComposer();
        Assert.False(composer.HasComposition);
        composer.Feed("ㄱ");
        Assert.True(composer.HasComposition);
        composer.Feed("ㅏ");
        Assert.True(composer.HasComposition);
    }

    [Fact]
    public void HasComposition_ReturnsFalse_AfterReset()
    {
        var composer = new HangulComposer();
        composer.Feed("ㄱ"); composer.Feed("ㅏ");
        Assert.True(composer.HasComposition);
        composer.Reset();
        Assert.False(composer.HasComposition);
    }

    [Fact]
    public void CompletedLength_TracksCompletedSyllables()
    {
        var composer = new HangulComposer();
        Assert.Equal(0, composer.CompletedLength);
        composer.Feed("ㅎ"); composer.Feed("ㅗ"); composer.Feed("ㅏ");
        Assert.Equal(0, composer.CompletedLength);
        composer.Feed("ㅓ");
        Assert.Equal(1, composer.CompletedLength);
    }

    [Fact]
    public void CompletedLength_IncludesNonHangulCharacters()
    {
        var composer = new HangulComposer();
        composer.Feed("a");
        Assert.Equal(1, composer.CompletedLength);
        composer.Feed("b");
        Assert.Equal(2, composer.CompletedLength);
    }

    [Fact]
    public void TotalBackspaceCount_ReturnsCorrectCount()
    {
        var composer = new HangulComposer();
        Assert.Equal(0, composer.TotalBackspaceCount);
        composer.Feed("ㅁ");
        Assert.Equal(1, composer.TotalBackspaceCount);
        composer.Feed("ㅜ");
        Assert.Equal(2, composer.TotalBackspaceCount);
        composer.Feed("ㄴ");
        Assert.Equal(3, composer.TotalBackspaceCount);
        composer.Reset();
        composer.Feed("ㅎ"); composer.Feed("ㅗ"); composer.Feed("ㅏ");
        Assert.Equal(2, composer.TotalBackspaceCount);
        composer.Feed("ㅅ");
        Assert.Equal(3, composer.TotalBackspaceCount);
        composer.Feed("ㅏ");
        Assert.Equal(3, composer.TotalBackspaceCount);
    }

    [Fact]
    public void Feed_Hae_Plus_SsangSiot_ComposesAsJongseong()
    {
        var composer = new HangulComposer();
        composer.Feed("ㅎ"); composer.Feed("ㅐ");
        Assert.Equal("해", composer.Current);
        composer.Feed("ㅆ");
        Assert.Equal("했", composer.Current);
        Assert.DoesNotContain("T", composer.Current);
    }
}