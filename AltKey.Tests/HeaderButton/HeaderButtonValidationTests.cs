using AltKey.Models;

namespace AltKey.Tests.HeaderButton;

public class HeaderButtonValidationTests
{
    [Fact]
    public void TryValidateSave_rejects_11th_custom_button()
    {
        var buttons = CreateCustomButtons(HeaderButtonConfig.MaxCustomButtonCount);
        var candidate = HeaderButtonConfig.CreateCustomDefault();

        var (valid, _) = HeaderButtonConfig.TryValidateSave(buttons, candidate, isEditingExisting: false);

        Assert.False(valid);
    }

    [Fact]
    public void TryValidateSave_allows_10th_custom_button()
    {
        var buttons = CreateCustomButtons(HeaderButtonConfig.MaxCustomButtonCount - 1);
        foreach (var button in buttons)
        {
            button.Visible = false;
        }
        var candidate = HeaderButtonConfig.CreateCustomDefault();

        var (valid, _) = HeaderButtonConfig.TryValidateSave(buttons, candidate, isEditingExisting: false);

        Assert.True(valid);
    }

    [Fact]
    public void TryValidateSave_rejects_9th_visible_button_on_left_side()
    {
        var buttons = CreateVisibleButtons("Left", HeaderButtonConfig.MaxVisibleButtonsLeft);
        var candidate = HeaderButtonConfig.CreateCustomDefault();
        candidate.Position = "Left";

        var (valid, sideName) = HeaderButtonConfig.TryValidateSave(buttons, candidate, isEditingExisting: false);

        Assert.False(valid);
        Assert.Equal("좌측", sideName);
    }

    [Fact]
    public void TryValidateSave_allows_8th_visible_button_on_left_side()
    {
        var buttons = CreateVisibleButtons("Left", HeaderButtonConfig.MaxVisibleButtonsLeft - 1);
        var candidate = HeaderButtonConfig.CreateCustomDefault();
        candidate.Position = "Left";

        var (valid, _) = HeaderButtonConfig.TryValidateSave(buttons, candidate, isEditingExisting: false);

        Assert.True(valid);
    }

    [Fact]
    public void TryValidateSave_does_not_double_count_existing_button()
    {
        var buttons = CreateVisibleButtons("Right", HeaderButtonConfig.MaxVisibleButtonsRight);
        var candidate = buttons[0];

        var (valid, _) = HeaderButtonConfig.TryValidateSave(buttons, candidate, isEditingExisting: true);

        Assert.True(valid);
    }

    [Fact]
    public void CountVisibleButtons_ignores_hidden_buttons()
    {
        var buttons = CreateVisibleButtons("Right", HeaderButtonConfig.MaxVisibleButtonsRight);
        buttons[0].Visible = false;

        var count = HeaderButtonConfig.CountVisibleButtons(buttons, "Right");

        Assert.Equal(HeaderButtonConfig.MaxVisibleButtonsRight - 1, count);
    }

    private static List<HeaderButtonConfig> CreateCustomButtons(int count) =>
        Enumerable.Range(0, count).Select(_ => HeaderButtonConfig.CreateCustomDefault()).ToList();

    private static List<HeaderButtonConfig> CreateVisibleButtons(string position, int count) =>
        Enumerable.Range(0, count)
            .Select(_ =>
            {
                var button = HeaderButtonConfig.CreateCustomDefault();
                button.Position = position;
                return button;
            })
            .ToList();
}
