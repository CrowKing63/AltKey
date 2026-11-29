using System.Text;
using System.Windows.Automation;

namespace AltKey.Services;

public sealed class AiTextCaptureService
{
    internal const int MaxAncestorDepth = 10;

    private readonly Func<ITextPatternWalker?> _walkerFactory;

    public AiTextCaptureService()
        : this(CreateRealWalker) { }

    internal AiTextCaptureService(Func<ITextPatternWalker?> walkerFactory)
        => _walkerFactory = walkerFactory;

    public string? CaptureSelectedText()
    {
        var walker = _walkerFactory();
        if (walker is null)
            return null;

        for (int depth = 0; depth < MaxAncestorDepth; depth++)
        {
            var text = walker.SelectedText();
            if (!string.IsNullOrWhiteSpace(text))
                return text;

            if (!walker.MoveToParent())
                break;
        }
        return null;
    }

    private static ITextPatternWalker? CreateRealWalker()
    {
        var focused = AutomationElement.FocusedElement;
        return focused is null ? null : new UiAutomationWalker(focused);
    }
}

internal interface ITextPatternWalker
{
    string? SelectedText();

    bool MoveToParent();
}

internal sealed class UiAutomationWalker : ITextPatternWalker
{
    private AutomationElement? _element;

    public UiAutomationWalker(AutomationElement element)
    {
        _element = element;
    }

    public string? SelectedText()
    {
        var el = _element;
        if (el is null)
            return null;

        try
        {
            if (!el.TryGetCurrentPattern(TextPattern.Pattern, out object? patternObj))
                return null;
            if (patternObj is not TextPattern tp)
                return null;
            if (tp.SupportedTextSelection == SupportedTextSelection.None)
                return null;

            var ranges = tp.GetSelection();
            if (ranges is null)
                return null;

            var sb = new StringBuilder();
            foreach (var range in ranges)
            {
                try
                {
                    sb.Append(range.GetText(-1));
                }
                catch
                {
                }
            }

            var text = sb.ToString();
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        catch
        {
            return null;
        }
    }

    public bool MoveToParent()
    {
        if (_element is null)
            return false;

        try
        {
            AutomationElement? parent = TreeWalker.ControlViewWalker.GetParent(_element);
            if (parent is null)
                return false;
            _element = parent;
            return true;
        }
        catch
        {
            return false;
        }
    }
}
