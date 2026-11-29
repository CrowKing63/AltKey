using AltKey.Models;

namespace AltKey.Tests.HeaderButton;

public class HeaderButtonResolveTargetTests
{
    [Fact]
    public void ResolveEditTarget_create_mode_ignores_existing_buttons()
    {
        var existing = HeaderButtonConfig.CreateCustomDefault();
        List<HeaderButtonConfig> buttons = [existing];

        var (target, isCreate, error) = HeaderButtonConfig.ResolveEditTarget(buttons, null, createNew: true);

        Assert.NotNull(target);
        Assert.True(isCreate);
        Assert.Null(error);
        Assert.NotEqual(existing.Id, target!.Id);
    }

    [Fact]
    public void ResolveEditTarget_returns_requested_button()
    {
        var existing = HeaderButtonConfig.CreateCustomDefault();
        List<HeaderButtonConfig> buttons = [existing];

        var (target, isCreate, error) = HeaderButtonConfig.ResolveEditTarget(buttons, existing.Id, createNew: false);

        Assert.Same(existing, target);
        Assert.False(isCreate);
        Assert.Null(error);
    }

    [Fact]
    public void ResolveEditTarget_returns_error_when_id_missing()
    {
        List<HeaderButtonConfig> buttons = [HeaderButtonConfig.CreateCustomDefault()];

        var (target, isCreate, error) = HeaderButtonConfig.ResolveEditTarget(buttons, "custom-not-there", createNew: false);

        Assert.Null(target);
        Assert.False(isCreate);
        Assert.NotNull(error);
    }

    [Fact]
    public void ResolveEditTarget_falls_back_to_create_when_no_id()
    {
        var existing = HeaderButtonConfig.CreateCustomDefault();
        List<HeaderButtonConfig> buttons = [existing];

        var (target, isCreate, error) = HeaderButtonConfig.ResolveEditTarget(buttons, null, createNew: false);

        Assert.NotNull(target);
        Assert.True(isCreate);
        Assert.Null(error);
        Assert.NotEqual(existing.Id, target!.Id);
    }
}