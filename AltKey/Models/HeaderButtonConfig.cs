using System.Text.Json.Serialization;

namespace AltKey.Models;

public enum HeaderButtonKind
{
    BuiltIn,
    Custom
}

public enum HeaderButtonDisplayMode
{
    IconOnly
}

public class HeaderButtonConfig
{
    public const int MaxCustomButtonCount = 10;

    public const int MaxVisibleButtonsLeft = 8;

    public const int MaxVisibleButtonsRight = 8;

    public string Id { get; set; } = "";

    public HeaderButtonKind Kind { get; set; } = HeaderButtonKind.BuiltIn;

    public bool Visible { get; set; } = true;

    public string Position { get; set; } = "Right";

    public HeaderButtonDisplayMode DisplayMode { get; set; } = HeaderButtonDisplayMode.IconOnly;

    public string IconText { get; set; } = "";

    public string Tooltip { get; set; } = "";

    public string AccessibleName { get; set; } = "";

    public KeyAction? CustomAction { get; set; }

    [JsonIgnore]
    public string DisplayName => Kind == HeaderButtonKind.BuiltIn
        ? GetDisplayName(Id)
        : (string.IsNullOrWhiteSpace(Tooltip) ? "커스텀 단축키" : Tooltip);

    [JsonIgnore]
    public string EffectiveIconText => Kind == HeaderButtonKind.BuiltIn
        ? GetBuiltInIconText(Id)
        : (string.IsNullOrWhiteSpace(IconText) ? "새" : IconText);

    [JsonIgnore]
    public string EffectiveTooltip => Kind == HeaderButtonKind.BuiltIn
        ? GetBuiltInTooltip(Id)
        : (string.IsNullOrWhiteSpace(Tooltip) ? "커스텀 상단바 단축키" : Tooltip);

    [JsonIgnore]
    public string EffectiveAccessibleName => Kind == HeaderButtonKind.BuiltIn
        ? GetBuiltInAccessibleName(Id)
        : (string.IsNullOrWhiteSpace(AccessibleName) ? EffectiveTooltip : AccessibleName);

    public const string IdClipboard = "Clipboard";
    public const string IdAutoComplete = "AutoComplete";
    public const string IdOsk = "Osk";
    public const string IdSettings = "Settings";
    public const string IdAi = "Ai";
    public const string IdScratchPad = "ScratchPad";

    private static readonly string[] FrontBuiltInIds = [IdScratchPad, IdAi];

    public static List<HeaderButtonConfig> CreateDefaults() =>
    [
        CreateBuiltIn(IdScratchPad, visible: false, position: "Right"),
        CreateBuiltIn(IdAi, visible: false, position: "Right"),
        CreateBuiltIn(IdClipboard, visible: true, position: "Right"),
        CreateBuiltIn(IdAutoComplete, visible: true, position: "Right"),
        CreateBuiltIn(IdOsk, visible: true, position: "Right"),
        CreateBuiltIn(IdSettings, visible: true, position: "Right"),
    ];

    public static List<HeaderButtonConfig> EnsureAllBuiltIns(List<HeaderButtonConfig> buttons)
    {
        var result = new List<HeaderButtonConfig>(buttons);
        var defaults = CreateDefaults();

        result.RemoveAll(b => b.Id == LegacyIdEmoji);
        result.RemoveAll(b => b.Id == LegacyIdOsIme);

        foreach (var item in result)
        {
            if (item.Kind == HeaderButtonKind.Custom && IsBuiltInId(item.Id))
            {
                item.Kind = HeaderButtonKind.BuiltIn;
                item.CustomAction = null;
                item.IconText = "";
                item.Tooltip = "";
                item.AccessibleName = "";
            }
        }

        int settingsIndex = result.FindIndex(b => b.Id == IdSettings);
        if (settingsIndex >= 0)
        {
            var trailingBuiltIns = new List<HeaderButtonConfig>();
            for (int i = result.Count - 1; i > settingsIndex; i--)
                if (result[i].Kind == HeaderButtonKind.BuiltIn)
                    trailingBuiltIns.Add(result[i]);

            foreach (var item in trailingBuiltIns)
                result.Remove(item);

            int insertAt = result.FindIndex(b => b.Id == IdSettings);
            for (int i = trailingBuiltIns.Count - 1; i >= 0; i--)
                result.Insert(insertAt++, trailingBuiltIns[i]);
        }

        var frontBlock = FrontBuiltInIds
            .Select(id => result.FirstOrDefault(b => b.Id == id) ?? defaults.First(d => d.Id == id))
            .ToList();
        foreach (var item in frontBlock)
            result.Remove(item);
        result.InsertRange(0, frontBlock);

        int insertBeforeSettings = result.FindIndex(b => b.Id == IdSettings);
        foreach (var builtIn in defaults)
        {
            if (result.All(b => b.Id != builtIn.Id))
            {
                if (insertBeforeSettings >= 0)
                {
                    result.Insert(insertBeforeSettings, builtIn);
                    insertBeforeSettings++;
                }
                else
                {
                    result.Add(builtIn);
                }
            }
        }

        return result;
    }

    public static HeaderButtonConfig CreateBuiltIn(string id, bool visible = true, string position = "Right") => new()
    {
        Id = id,
        Kind = HeaderButtonKind.BuiltIn,
        Visible = visible,
        Position = NormalizePosition(position),
        DisplayMode = HeaderButtonDisplayMode.IconOnly
    };

    public static HeaderButtonConfig CreateCustomDefault() => new()
    {
        Id = $"custom-{Guid.NewGuid():N}",
        Kind = HeaderButtonKind.Custom,
        Visible = true,
        Position = "Right",
        DisplayMode = HeaderButtonDisplayMode.IconOnly,
        IconText = "새",
        Tooltip = "새 상단바 단축키",
        AccessibleName = "새 상단바 단축키",
        CustomAction = new SendKeyAction("VK_A")
    };

    public static bool IsBuiltInId(string id) => id is
        IdClipboard or IdAutoComplete or IdOsk or IdSettings or IdAi or IdScratchPad;

    private const string LegacyIdEmoji = "Emoji";

    private const string LegacyIdOsIme = "OsIme";

    public static string GetDisplayName(string id) => id switch
    {
        IdClipboard => "클립보드",
        IdAutoComplete => "자동완성",
        IdOsk => "화면 키보드",
        IdSettings => "설정",
        IdAi => "AI",
        IdScratchPad => "빠른 메모",
        _ => "커스텀 단축키"
    };

    public static string GetBuiltInIconText(string id) => id switch
    {
        IdClipboard => "📋",
        IdAutoComplete => "제안",
        IdOsk => "⌨",
        IdSettings => "⚙",
        IdAi => "✨",
        IdScratchPad => "✏️",
        _ => "?"
    };

    public static string GetBuiltInTooltip(string id) => id switch
    {
        IdClipboard => "클립보드 열기",
        IdAutoComplete => "자동완성 토글",
        IdOsk => "화면 키보드 열기/닫기",
        IdSettings => "설정 열기",
        IdAi => "AI 텍스트 처리",
        IdScratchPad => "빠른 메모 열기",
        _ => GetDisplayName(id)
    };

    public static string GetBuiltInAccessibleName(string id) => id switch
    {
        IdClipboard => "클립보드 버튼",
        IdAutoComplete => "자동완성 토글 버튼",
        IdOsk => "화면 키보드 버튼",
        IdSettings => "설정 버튼",
        IdAi => "AI 텍스트 처리 버튼",
        IdScratchPad => "빠른 메모 버튼",
        _ => GetDisplayName(id)
    };

    public static string NormalizePosition(string? position) =>
        string.Equals(position, "Left", StringComparison.OrdinalIgnoreCase) ? "Left" : "Right";

    public static int GetMaxVisibleButtons(string? position) =>
        NormalizePosition(position) == "Left" ? MaxVisibleButtonsLeft : MaxVisibleButtonsRight;

    public static int CountCustomButtons(IEnumerable<HeaderButtonConfig> buttons, string? excludingId = null) =>
        buttons.Count(button =>
            button.Kind == HeaderButtonKind.Custom
            && !string.Equals(button.Id, excludingId, StringComparison.Ordinal));

    public static int CountVisibleButtons(IEnumerable<HeaderButtonConfig> buttons, string? position, string? excludingId = null)
    {
        var normalizedPosition = NormalizePosition(position);
        return buttons.Count(button =>
            button.Visible
            && NormalizePosition(button.Position) == normalizedPosition
            && !string.Equals(button.Id, excludingId, StringComparison.Ordinal));
    }


    public static (bool valid, string? sideName) TryValidateLayout(IEnumerable<HeaderButtonConfig> buttons)
    {
        if (CountVisibleButtons(buttons, "Left") > MaxVisibleButtonsLeft)
            return (false, "좌측");
        if (CountVisibleButtons(buttons, "Right") > MaxVisibleButtonsRight)
            return (false, "우측");
        return (true, null);
    }

    public static (bool valid, string? sideName) TryValidateSave(
        IEnumerable<HeaderButtonConfig> buttons,
        HeaderButtonConfig candidate,
        bool isEditingExisting)
    {
        if (!isEditingExisting
            && CountCustomButtons(buttons, candidate.Id) >= MaxCustomButtonCount)
        {
            return (false, null);
        }

        if (!candidate.Visible)
            return (true, null);

        var maxVisibleButtons = GetMaxVisibleButtons(candidate.Position);
        var visibleOnSide = CountVisibleButtons(buttons, candidate.Position, candidate.Id);
        if (visibleOnSide >= maxVisibleButtons)
        {
            return (false, NormalizePosition(candidate.Position) == "Left" ? "좌측" : "우측");
        }

        return (true, null);
    }


    public static List<HeaderButtonConfig> MoveWithinSide(List<HeaderButtonConfig> buttons, string id, bool up)
    {
        var result = new List<HeaderButtonConfig>(buttons);
        var index = result.FindIndex(button => button.Id == id);
        if (index < 0)
            return result;

        var step = up ? -1 : 1;
        for (var next = index + step; next >= 0 && next < result.Count; next += step)
        {
            if (NormalizePosition(result[next].Position) == NormalizePosition(result[index].Position))
            {
                (result[index], result[next]) = (result[next], result[index]);
                return result;
            }
        }

        return result;
    }

    public static List<HeaderButtonConfig> MoveToOtherSideEnd(List<HeaderButtonConfig> buttons, string id)
    {
        var result = new List<HeaderButtonConfig>(buttons);
        var index = result.FindIndex(button => button.Id == id);
        if (index < 0)
            return result;

        var item = result[index];
        result.RemoveAt(index);
        item.Position = NormalizePosition(item.Position) == "Left" ? "Right" : "Left";
        result.Add(item);
        return result;
    }


    public static (HeaderButtonConfig? target, bool isCreate, string? error) ResolveEditTarget(
        IEnumerable<HeaderButtonConfig> buttons,
        string? requestedId,
        bool createNew)
    {
        if (createNew)
        {
            return (CreateCustomDefault(), true, null);
        }

        if (!string.IsNullOrWhiteSpace(requestedId))
        {
            var target = buttons.FirstOrDefault(button =>
                button.Kind == HeaderButtonKind.Custom && button.Id == requestedId);
            if (target is null)
            {
                return (null, false, $"상단바 단축키를 찾을 수 없습니다. (ID: {requestedId})");
            }

            return (target, false, null);
        }

        return (CreateCustomDefault(), true, null);
    }
}
