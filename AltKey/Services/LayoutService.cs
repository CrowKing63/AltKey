using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using AltKey.Models;

namespace AltKey.Services;

public class LayoutService
{
    public static readonly HashSet<string> BuiltinNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Basic",
        "Basic Plus"
    };

    public static bool IsBuiltin(string name) => BuiltinNames.Contains(name);

    private readonly string _layoutsDir;
    private readonly Dictionary<string, LayoutConfig> _cache = [];
    private readonly HashSet<string> _migratedNames = new(StringComparer.OrdinalIgnoreCase);

    public bool IsLayoutMigrated(string name)
    {
        if (_migratedNames.Contains(name)) return true;

        var path = Path.Combine(_layoutsDir, name + ".json");
        if (!File.Exists(path)) return false;
        try
        {
            return File.ReadAllText(path).Contains("ToggleKoreanSubmode", StringComparison.Ordinal);
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    public event Action? LayoutsChanged;

    public LayoutService() : this(PathResolver.LayoutsDir) { }

    public LayoutService(string layoutsDir, string? builtinSourceDir = null)
    {
        _layoutsDir = layoutsDir;
        Directory.CreateDirectory(_layoutsDir);
        SeedBuiltinLayouts(builtinSourceDir ?? Path.Combine(PathResolver.ExeDir, "layouts"));
    }

    private void SeedBuiltinLayouts(string sourceDir)
    {
        if (!Directory.Exists(sourceDir)) return;

        foreach (var name in BuiltinNames)
        {
            var target = Path.Combine(_layoutsDir, name + ".json");
            var source = Path.Combine(sourceDir, name + ".json");
            if (!File.Exists(source)) continue;
            if (string.Equals(Path.GetFullPath(target), Path.GetFullPath(source), StringComparison.OrdinalIgnoreCase))
                continue;
            File.Copy(source, target, overwrite: true);
        }
    }

    public IReadOnlyList<string> GetAvailableLayouts()
    {
        return Directory.GetFiles(_layoutsDir, "*.json")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(n => n is not null)
            .Select(n => n!)
            .OrderBy(n => n)
            .ToList();
    }

    public LayoutConfig Load(string name)
    {
        if (_cache.TryGetValue(name, out var cached)) return cached;

        var path = Path.Combine(_layoutsDir, $"{name}.json");
        if (!File.Exists(path))
            throw new FileNotFoundException($"레이아웃 파일 없음: {path}");

        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (IOException ex)
        {
            throw new InvalidDataException($"레이아웃 파일 읽기 실패: {name}", ex);
        }

        json = MigrateLegacyLayoutJson(json, name);

        LayoutConfig layout;
        try
        {
            layout = JsonSerializer.Deserialize<LayoutConfig>(json, JsonOptions.Default)
                ?? throw new InvalidDataException($"레이아웃 파싱 결과 null: {name}");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"레이아웃 JSON 파싱 실패: {name} — {ex.Message}", ex);
        }

        _cache[name] = layout;
        return layout;
    }

    private string MigrateLegacyLayoutJson(string json, string name)
    {
        if (!json.Contains("ToggleKoreanSubmode", StringComparison.Ordinal))
            return json;

        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json);
        }
        catch (JsonException)
        {
            return json;
        }

        if (root is null)
            return json;

        bool migrated = false;
        MigrateTree(root, ref migrated);
        if (!migrated)
            return json;

        _migratedNames.Add(name);
        return root.ToJsonString();
    }

    private static void MigrateTree(JsonNode node, ref bool migrated)
    {
        switch (node)
        {
            case JsonObject obj:
                if (obj["type"] is JsonValue typeNode
                    && typeNode.TryGetValue<string>(out var typeName)
                    && typeName == "ToggleKoreanSubmode")
                {
                    foreach (var key in obj.ToList().Select(p => p.Key).ToList())
                        obj.Remove(key);
                    obj["type"] = "SendKey";
                    obj["vk"] = "VK_HANGUL";
                    migrated = true;
                    return;
                }
                foreach (var prop in obj.ToList())
                {
                    if (prop.Value is not null)
                        MigrateTree(prop.Value, ref migrated);
                }
                break;
            case JsonArray arr:
                foreach (var child in arr)
                {
                    if (child is not null)
                        MigrateTree(child, ref migrated);
                }
                break;
        }
    }

    public LayoutConfig? TryLoad(string name, Action<Exception>? onError = null)
    {
        try { return Load(name); }
        catch (Exception ex)
        {
            onError?.Invoke(ex);
            return null;
        }
    }

    public void Save(string name, LayoutConfig config)
    {
        var path = Path.Combine(_layoutsDir, name + ".json");
        var json = JsonSerializer.Serialize(config, JsonOptions.Default);
        File.WriteAllText(path, json);
        InvalidateCache();
        LayoutsChanged?.Invoke();
    }

    public bool Delete(string name)
    {
        if (IsBuiltin(name)) return false;

        var path = Path.Combine(_layoutsDir, name + ".json");
        if (!File.Exists(path)) return false;
        File.Delete(path);
        InvalidateCache();
        LayoutsChanged?.Invoke();
        return true;
    }

    public void InvalidateCache()
    {
        _cache.Clear();
        _migratedNames.Clear();
    }

    public void NotifyExternalLayoutsChanged()
    {
        InvalidateCache();
        LayoutsChanged?.Invoke();
    }
}
