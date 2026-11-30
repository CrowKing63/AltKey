using System.Windows;
using AltKey.ViewModels;
using AltKey.Views;
using Microsoft.Extensions.DependencyInjection;

namespace AltKey.Tools;

internal static class ToolWindowRegistry
{
    private static readonly Dictionary<string, Window> _open = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string?> _extraArgs = new(StringComparer.OrdinalIgnoreCase);

    public static Window GetOrCreate(string toolName, string? extraArgs = null, Window? owner = null)
    {
        Window? toClose = null;
        lock (_open)
        {
            if (_open.TryGetValue(toolName, out var existing) && existing is { IsLoaded: true })
            {
                var argsChanged = toolName.Equals("header-shortcut", StringComparison.OrdinalIgnoreCase)
                    && !string.Equals(_extraArgs.GetValueOrDefault(toolName), extraArgs, StringComparison.Ordinal);

                if (!argsChanged)
                {
                    return existing;
                }

                _open.Remove(toolName);
                _extraArgs.Remove(toolName);
                toClose = existing;
            }

            var window = CreateWindow(toolName, extraArgs, owner);
            _open[toolName] = window;
            _extraArgs[toolName] = extraArgs;
            window.Closed += (_, _) =>
            {
                lock (_open)
                {
                    if (_open.TryGetValue(toolName, out var current) && ReferenceEquals(current, window))
                    {
                        _open.Remove(toolName);
                        _extraArgs.Remove(toolName);
                    }
                }
            };
        }

        toClose?.Close();
        return _open[toolName];
    }

    private static Window CreateWindow(string toolName, string? extraArgs, Window? owner)
    {
        Window window = toolName.ToLowerInvariant() switch
        {
            "layout" => new LayoutEditorWindow(App.Services.GetRequiredService<LayoutEditorViewModel>()),
            "dictionary" => new UserDictionaryEditorWindow(App.Services.GetRequiredService<UserDictionaryEditorViewModel>()),
            "profile" => new ProfileMappingEditorWindow(),
            "ai-prompt" => new AiPromptEditorWindow(),
            "header-shortcut" => CreateHeaderShortcutWindow(extraArgs),
            _ => throw new ArgumentException($"지원하지 않는 도구 이름: {toolName}"),
        };

        if (owner is not null)
        {
            window.Owner = owner;
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }

        return window;
    }

    private static Window CreateHeaderShortcutWindow(string? extraArgs)
    {
        var headerButtonId = GetArgumentValue(extraArgs, "--header-button-id");
        var createNew = string.Equals(
            GetArgumentValue(extraArgs, "--header-button-mode"),
            "create",
            StringComparison.OrdinalIgnoreCase);
        return new HeaderShortcutEditorWindow(headerButtonId, createNew);
    }

    internal static string? GetArgumentValue(string? args, string optionName)
    {
        if (string.IsNullOrWhiteSpace(args))
        {
            return null;
        }

        var parts = args.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < parts.Length; i++)
        {
            if (!string.Equals(parts[i], optionName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (i + 1 < parts.Length)
            {
                return parts[i + 1];
            }
        }

        return null;
    }
}
