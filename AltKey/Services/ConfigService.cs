using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using AltKey.Models;

namespace AltKey.Services;

public class ConfigService
{
    public AppConfig Current { get; private set; } = new();

    public event Action<string?>? ConfigChanged;

    public ConfigService()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(PathResolver.ConfigPath)!);
        Load();
    }

    public void Load()
    {
        var fileExists = File.Exists(PathResolver.ConfigPath);
        var migratedSoundPreset = false;
        var migratedAiPreset = false;
        if (fileExists)
        {
            try
            {
                var json = File.ReadAllText(PathResolver.ConfigPath);
                json = MigrateSoundPresetJson(json);
                Current = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions.Default) ?? new();

                if (!Current.SoundPresetMigratedV2)
                {
                    Current.SoundPreset = MigrateSoundPresetValue(Current.SoundPreset);
                    Current.SoundPresetMigratedV2 = true;
                    migratedSoundPreset = true;
                }

                MigrateWindowConfig(json);
                MigrateAiBackend(json);
                if (MigrateAiPreset(json))
                {
                    migratedAiPreset = true;
                }
            }
            catch
            {
                Current = new AppConfig();
            }
        }

        var changed = EnsureHeaderButtonDefaults();

        if (fileExists && NormalizeHeaderButtons())
        {
            changed = true;
        }

        if (migratedSoundPreset)
        {
            changed = true;
        }

        if (migratedAiPreset)
        {
            changed = true;
        }

        if (changed || !fileExists)
        {
            Save();
        }
    }

    private bool EnsureHeaderButtonDefaults()
    {
        Current.HeaderButtons ??= [];
        if (Current.HeaderButtons.Count == 0)
        {
            Current.HeaderButtons = HeaderButtonConfig.CreateDefaults();
            return true;
        }
        return false;
    }

    public void ReloadFromDiskAndNotify(string? propertyName = null)
    {
        Load();
        ConfigChanged?.Invoke(propertyName);
    }

    private void MigrateAiBackend(string json)
    {
        try
        {
            var node = JsonNode.Parse(json)?.AsObject();
            if (node == null)
                return;

            var hasKey = node.Any(k => string.Equals(k.Key, "ai_backend", StringComparison.OrdinalIgnoreCase));
            if (hasKey)
                return;

            if (!string.IsNullOrWhiteSpace(Current.AiEndpoint))
                Current.AiBackend = "api";
        }
        catch
        {
        }
    }

    private bool MigrateAiPreset(string json)
    {
        try
        {
            var node = JsonNode.Parse(json)?.AsObject();
            if (node == null)
                return false;

            if (node.Any(k => string.Equals(k.Key, "ai_preset_use_enabled", StringComparison.OrdinalIgnoreCase)))
                return false;

            if (node.Any(k => string.Equals(k.Key, "ai_preset_id", StringComparison.OrdinalIgnoreCase)))
            {
                if (!string.Equals(Current.AiPresetId, AiPresetCatalog.CustomId, StringComparison.Ordinal))
                    return false;

                Current.AiPresetId = "translate";
                Current.AiPresetUseEnabled = false;
                return true;
            }

            var prompt = Current.AiDefaultPrompt;
            if (string.IsNullOrWhiteSpace(prompt)
                || string.Equals(prompt, AiPresetCatalog.LegacyTranslatePrompt, StringComparison.Ordinal)
                || string.Equals(prompt, AiPresetCatalog.TranslatePrompt, StringComparison.Ordinal))
                return false;

            Current.AiPresetUseEnabled = false;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string MigrateSoundPresetJson(string json)
    {
        try
        {
            var node = JsonNode.Parse(json)?.AsObject();
            if (node == null || !node.Any(k => string.Equals(k.Key, "sound_preset", StringComparison.OrdinalIgnoreCase)))
                return json;

            foreach (var pair in node)
            {
                if (!string.Equals(pair.Key, "sound_preset", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (pair.Value is JsonValue v && v.GetValueKind() == JsonValueKind.Number)
                    return json;

                int value = 1;
                if (pair.Value is JsonValue s && s.GetValueKind() == JsonValueKind.String
                    && int.TryParse(s.GetValue<string>(), out var parsed))
                    value = parsed;
                node[pair.Key] = JsonValue.Create(value);
            }
            return node.ToJsonString();
        }
        catch
        {
            return json;
        }
    }

    private static int MigrateSoundPresetValue(int value) => value switch
    {
        1 => 1,
        2 => 2,
        3 => 1,
        4 => 1,
        5 => 3,
        6 => 4,
        7 => 5,
        8 => 6,
        9 => 7,
        _ => value
    };

    private void MigrateWindowConfig(string json)
    {
        try
        {
            var node = JsonNode.Parse(json)?["Window"]?.AsObject();
            if (node == null || node.ContainsKey("Scale"))
                return;

            if (node.TryGetPropertyValue("Width", out var widthNode) && widthNode != null)
            {
                var width = (double)widthNode;
                var scale = (int)Math.Round(width / 900.0 * 100);
                Current.Window.Scale = Math.Clamp(scale, 60, 200);
            }
        }
        catch
        {
        }
    }

    private bool NormalizeHeaderButtons()
    {
        var changed = false;

        foreach (var button in Current.HeaderButtons)
        {
            var normalizedPosition = HeaderButtonConfig.NormalizePosition(button.Position);
            if (button.Position != normalizedPosition)
            {
                button.Position = normalizedPosition;
                changed = true;
            }

            if (button.DisplayMode != HeaderButtonDisplayMode.IconOnly)
            {
                button.DisplayMode = HeaderButtonDisplayMode.IconOnly;
                changed = true;
            }

            if (button.Kind == HeaderButtonKind.BuiltIn && !HeaderButtonConfig.IsBuiltInId(button.Id))
            {
                button.Kind = HeaderButtonKind.Custom;
                changed = true;
            }

            if (button.Kind != HeaderButtonKind.Custom)
                continue;

            if (string.IsNullOrWhiteSpace(button.Id))
            {
                button.Id = HeaderButtonConfig.CreateCustomDefault().Id;
                changed = true;
            }

            var iconText = string.IsNullOrWhiteSpace(button.IconText) ? "새" : button.IconText.Trim();
            if (button.IconText != iconText)
            {
                button.IconText = iconText;
                changed = true;
            }

            var tooltip = string.IsNullOrWhiteSpace(button.Tooltip) ? "커스텀 상단바 단축키" : button.Tooltip.Trim();
            if (button.Tooltip != tooltip)
            {
                button.Tooltip = tooltip;
                changed = true;
            }

            var accessibleName = string.IsNullOrWhiteSpace(button.AccessibleName) ? button.Tooltip : button.AccessibleName.Trim();
            if (button.AccessibleName != accessibleName)
            {
                button.AccessibleName = accessibleName;
                changed = true;
            }

            if (button.CustomAction is null)
            {
                button.CustomAction = new SendKeyAction("VK_A");
                changed = true;
            }
        }

        var visibleLeft = 0;
        var visibleRight = 0;
        foreach (var button in Current.HeaderButtons)
        {
            if (!button.Visible)
                continue;

            if (HeaderButtonConfig.NormalizePosition(button.Position) == "Left")
            {
                if (visibleLeft >= HeaderButtonConfig.MaxVisibleButtonsLeft)
                {
                    button.Visible = false;
                    changed = true;
                    continue;
                }

                visibleLeft++;
                continue;
            }

            if (visibleRight >= HeaderButtonConfig.MaxVisibleButtonsRight)
            {
                button.Visible = false;
                changed = true;
                continue;
            }

            visibleRight++;
        }

        return changed;
    }

    public void ResetToDefaults()
    {
        Current = new AppConfig();
        EnsureHeaderButtonDefaults();
        Save();
        ConfigChanged?.Invoke(null);
    }

    public void Save()
    {
        const int maxRetries = 3;
        for (int i = 0; i < maxRetries; i++)
        {
            try
            {
                File.WriteAllText(
                    PathResolver.ConfigPath,
                    JsonSerializer.Serialize(Current, JsonOptions.Default));
                return;
            }
            catch (IOException) when (i < maxRetries - 1)
            {
                Thread.Sleep(300);
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AltKey] Config save denied: {ex.Message}");
                return;
            }
        }
    }

    public void Update(Action<AppConfig> updater, string? propertyName = null)
    {
        updater(Current);
        Save();
        ConfigChanged?.Invoke(propertyName);
    }
}
