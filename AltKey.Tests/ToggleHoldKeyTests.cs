using System.Text.Json;
using AltKey.Models;
using AltKey.Services;
using AltKey.ViewModels;

namespace AltKey.Tests;

public class ToggleHoldKeyTests
{
    [Fact]
    public void KeySlot_toggle_hold_round_trips_through_json()
    {
        var slot = new KeySlot("⇧", null, new SendKeyAction("VK_SHIFT"), 1.0, 1.0, "", 0.0,
            null, null, null, null, null, null, null, true);

        var json = JsonSerializer.Serialize(slot, JsonOptions.Default);
        Assert.Contains("\"toggle_hold\": true", json);

        var restored = JsonSerializer.Deserialize<KeySlot>(json, JsonOptions.Default)!;
        Assert.True(restored.ToggleHold);
    }

    [Fact]
    public void KeySlot_without_toggle_hold_serializes_default_false()
    {
        var slot = new KeySlot("A", null, new SendKeyAction("VK_A"));

        var json = JsonSerializer.Serialize(slot, JsonOptions.Default);
        Assert.Contains("\"toggle_hold\": false", json);

        var restored = JsonSerializer.Deserialize<KeySlot>(json, JsonOptions.Default)!;
        Assert.False(restored.ToggleHold);
    }

    [Fact]
    public void EditableKeySlotVm_toggle_hold_flows_into_key_slot()
    {
        var slot = new EditableKeySlotVm
        {
            EditLabel = "⇧",
            EditAction = new SendKeyAction("VK_SHIFT"),
            UseToggleHold = true
        };

        var keySlot = slot.ToKeySlot();
        Assert.True(keySlot.ToggleHold);
    }

    [Fact]
    public void Editor_load_maps_toggle_hold_and_save_preserves_it()
    {
        LayoutEditorViewModelTests.RunSta(() =>
        {
            var repo = new LayoutEditorViewModelTests.FakeLayoutRepository();
            repo.Seed("toggle-layout", new LayoutConfig("toggle-layout", null,
            [
                new KeyColumn(0,
                [
                    new KeyRow([
                        new KeySlot("⇧", null, new SendKeyAction("VK_SHIFT"), 1.0, 1.0, "", 0.0,
                            null, null, null, null, null, null, null, true)
                    ])
                ])
            ]));

            var vm = new LayoutEditorViewModel(repo, new ConfigService());
            vm.LoadLayout("toggle-layout");

            Assert.True(vm.Columns[0].Rows[0].Keys[0].UseToggleHold);

            vm.SelectedKey = vm.Columns[0].Rows[0].Keys[0];
            vm.SaveCommand.Execute(null);

            var savedKey = repo.LastSavedConfig!.Columns![0].Rows![0].Keys[0];
            Assert.True(savedKey.ToggleHold);
        });
    }

    [Fact]
    public void Editor_unchecked_toggle_hold_saves_false()
    {
        LayoutEditorViewModelTests.RunSta(() =>
        {
            var repo = new LayoutEditorViewModelTests.FakeLayoutRepository();
            repo.Seed("plain-layout", new LayoutConfig("plain-layout", null,
            [
                new KeyColumn(0,
                [
                    new KeyRow([
                        new KeySlot("ㅁ", null, new SendKeyAction("VK_A"), 1.0, 1.0, "", 0.0, "a", null)
                    ])
                ])
            ]));

            var vm = new LayoutEditorViewModel(repo, new ConfigService());
            vm.LoadLayout("plain-layout");

            Assert.False(vm.Columns[0].Rows[0].Keys[0].UseToggleHold);

            vm.SelectedKey = vm.Columns[0].Rows[0].Keys[0];
            vm.SaveCommand.Execute(null);

            var savedKey = repo.LastSavedConfig!.Columns![0].Rows![0].Keys[0];
            Assert.False(savedKey.ToggleHold);
        });
    }
}
