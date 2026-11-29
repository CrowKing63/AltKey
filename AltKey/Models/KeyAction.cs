using System.Text.Json.Serialization;

namespace AltKey.Models;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(SendKeyAction),       "SendKey")]
[JsonDerivedType(typeof(SendComboAction),     "SendCombo")]
[JsonDerivedType(typeof(ToggleStickyAction),  "ToggleSticky")]
[JsonDerivedType(typeof(SwitchLayoutAction),  "SwitchLayout")]
[JsonDerivedType(typeof(RunAppAction),        "RunApp")]
[JsonDerivedType(typeof(BoilerplateAction),   "Boilerplate")]
[JsonDerivedType(typeof(ShellCommandAction),  "ShellCommand")]
[JsonDerivedType(typeof(VolumeControlAction), "VolumeControl")]
[JsonDerivedType(typeof(ClipboardPasteAction),"ClipboardPaste")]
[JsonDerivedType(typeof(ToggleFunctionLayerAction), "ToggleFunctionLayer")]
[JsonDerivedType(typeof(AiAction),               "Ai")]
public abstract record KeyAction;

public record SendKeyAction(string Vk)               : KeyAction;
public record SendComboAction(List<string> Keys)     : KeyAction;
public record ToggleStickyAction(string Vk)          : KeyAction;
public record SwitchLayoutAction(string Name)        : KeyAction;


public record RunAppAction(string Path, string Args = "") : KeyAction;

public record BoilerplateAction(string Text) : KeyAction;

public record ShellCommandAction(string Command, string Shell = "cmd", bool Hidden = true) : KeyAction;

public record VolumeControlAction(string Direction, int Step = 5) : KeyAction;

public record ClipboardPasteAction(string Text) : KeyAction;

public sealed record ToggleFunctionLayerAction() : KeyAction;

public record AiAction(string Prompt = "") : KeyAction;
