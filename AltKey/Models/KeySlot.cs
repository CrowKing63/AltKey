using System.Text.Json.Serialization;

namespace AltKey.Models;

public record KeySlot(
    string Label,
    [property: JsonPropertyName("shift_label")]       string? ShiftLabel,
    KeyAction? Action,
    double Width = 1.0,
    double Height = 1.0,
    [property: JsonPropertyName("style_key")]         string StyleKey = "",
    [property: JsonPropertyName("gap_before")]        double GapBefore = 0.0,
    [property: JsonPropertyName("english_label")]      string? EnglishLabel = null,
    [property: JsonPropertyName("english_shift_label")] string? EnglishShiftLabel = null,
    [property: JsonPropertyName("fn_action")]          KeyAction? FunctionAction = null,
    [property: JsonPropertyName("fn_label")]           string? FunctionLabel = null,
    [property: JsonPropertyName("fn_shift_label")]     string? FunctionShiftLabel = null,
    [property: JsonPropertyName("fn_english_label")]   string? FunctionEnglishLabel = null,
    [property: JsonPropertyName("fn_english_shift_label")] string? FunctionEnglishShiftLabel = null,
    [property: JsonPropertyName("toggle_hold")]         bool ToggleHold = false
);
