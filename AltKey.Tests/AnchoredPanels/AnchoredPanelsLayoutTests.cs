using System.Windows;
using AltKey.Services;
using Xunit;

namespace AltKey.Tests.AnchoredPanels;

public class AnchoredPanelsLayoutTests
{
    private static readonly Rect WorkArea = new(0, 0, 1920, 1040);

    private static AnchoredPanelsLayout.PanelSpec Clipboard() => new("clipboard", 0, 360, 400);
    private static AnchoredPanelsLayout.PanelSpec ScratchPad() => new("scratchpad", 1, 600, 400);


    [Fact]
    public void 단일_패널_키보드_상반부_이면_아래에_수평_중앙()
    {
        var keyboard = new Rect(660, 100, 900, 350);
        var result = AnchoredPanelsLayout.PlacePanels(keyboard, WorkArea, [ScratchPad()]);

        var (left, top) = result["scratchpad"];
        Assert.Equal(810, left, 2);
        Assert.Equal(454, top, 2);
    }

    [Fact]
    public void 단일_패널_키보드_하반부_이면_위에_수평_중앙()
    {
        var keyboard = new Rect(660, 700, 900, 350);
        var result = AnchoredPanelsLayout.PlacePanels(keyboard, WorkArea, [ScratchPad()]);

        var (left, top) = result["scratchpad"];
        Assert.Equal(810, left, 2);
        Assert.Equal(296, top, 2);
    }

    [Fact]
    public void 단일_패널_키보드_좁아도_중앙_기준()
    {
        var keyboard = new Rect(100, 100, 400, 350);
        var result = AnchoredPanelsLayout.PlacePanels(keyboard, WorkArea, [ScratchPad()]);

        Assert.Equal(0, result["scratchpad"].left, 2);
        Assert.Equal(454, result["scratchpad"].top, 2);
    }

    [Fact]
    public void 단일_패널_오른쪽_끝_클램프()
    {
        var keyboard = new Rect(1700, 100, 900, 350);
        var result = AnchoredPanelsLayout.PlacePanels(keyboard, WorkArea, [ScratchPad()]);

        Assert.Equal(1320, result["scratchpad"].left, 2);
        Assert.Equal(454, result["scratchpad"].top, 2);
    }

    [Fact]
    public void 단일_패널_정확히_중심선_위면_위로_배치()
    {
        var keyboard = new Rect(660, WorkArea.Top + WorkArea.Height / 2, 900, 350);
        var result = AnchoredPanelsLayout.PlacePanels(keyboard, WorkArea, [ScratchPad()]);

        Assert.Equal(520 - 400 - 4, result["scratchpad"].top, 2);
    }

    [Fact]
    public void 단일_패널_극소_작업_영역_범위_내()
    {
        var tinyWorkArea = new Rect(0, 0, 500, 400);
        var keyboard = new Rect(0, 250, 400, 100);
        var result = AnchoredPanelsLayout.PlacePanels(keyboard, tinyWorkArea, [ScratchPad()]);

        Assert.Equal(0, result["scratchpad"].left, 2);
        Assert.Equal(0, result["scratchpad"].top, 2);
    }


    [Fact]
    public void 복수_패널_아래_배치면_상단_동일선_총너비_중앙()
    {
        var keyboard = new Rect(660, 100, 900, 350);
        var result = AnchoredPanelsLayout.PlacePanels(keyboard, WorkArea, [Clipboard(), ScratchPad()]);

        Assert.Equal(628, result["clipboard"].left, 2);
        Assert.Equal(992, result["scratchpad"].left, 2);

        double rowTop = keyboard.Bottom + 4;
        Assert.Equal(rowTop, result["clipboard"].top, 2);
        Assert.Equal(rowTop, result["scratchpad"].top, 2);

        double rowBottom = rowTop + 400;
        Assert.Equal(rowBottom, result["clipboard"].top + 400, 2);
        Assert.Equal(rowBottom, result["scratchpad"].top + 400, 2);

        Assert.True(result["clipboard"].left < result["scratchpad"].left);
    }

    [Fact]
    public void 복수_패널_위_배치면_하단_동일선_총너비_중앙()
    {
        var keyboard = new Rect(660, 700, 900, 350);
        var result = AnchoredPanelsLayout.PlacePanels(keyboard, WorkArea, [Clipboard(), ScratchPad()]);

        Assert.Equal(628, result["clipboard"].left, 2);
        Assert.Equal(992, result["scratchpad"].left, 2);

        double rowBottom = keyboard.Top - 4;
        Assert.Equal(rowBottom, result["clipboard"].top + 400, 2);
        Assert.Equal(rowBottom, result["scratchpad"].top + 400, 2);

        double rowTop = rowBottom - 400;
        Assert.Equal(rowTop, result["clipboard"].top, 2);
        Assert.Equal(rowTop, result["scratchpad"].top, 2);
    }

    [Fact]
    public void 복수_패널_총너비가_작업영역을_넘으면_폴백()
    {
        var narrowArea = new Rect(0, 0, 900, 1040);
        var keyboard = new Rect(300, 100, 500, 350);
        var result = AnchoredPanelsLayout.PlacePanels(keyboard, narrowArea, [Clipboard(), ScratchPad()]);

        Assert.Equal(keyboard.Bottom + 4, result["clipboard"].top, 2);
        Assert.Equal(0, result["scratchpad"].top, 2);

        Assert.Equal(300 + (500 - 360) / 2, result["clipboard"].left, 2);
        Assert.Equal(300 + (500 - 600) / 2, result["scratchpad"].left, 2);
    }

    [Fact]
    public void 복수_패널_경계_클램프()
    {
        var keyboard = new Rect(0, 100, 400, 350);
        var result = AnchoredPanelsLayout.PlacePanels(keyboard, WorkArea, [Clipboard(), ScratchPad()]);

        Assert.Equal(0, result["clipboard"].left, 2);
        Assert.Equal(364, result["scratchpad"].left, 2);
    }

    [Fact]
    public void 빈_목록이면_빈_결과()
    {
        var keyboard = new Rect(660, 100, 900, 350);
        var result = AnchoredPanelsLayout.PlacePanels(keyboard, WorkArea, []);

        Assert.Empty(result);
    }
}
