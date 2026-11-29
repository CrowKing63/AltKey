using System.Windows;

namespace AltKey.Services;

internal static class AnchoredPanelsLayout
{
    internal const double Gap = 4.0;

    public readonly record struct PanelSpec(string Id, int Order, double Width, double Height);

    internal static IReadOnlyDictionary<string, (double left, double top)> PlacePanels(
        Rect keyboardRect,
        Rect workArea,
        IEnumerable<PanelSpec> panels)
    {
        var list = panels.OrderBy(p => p.Order).ToList();
        if (list.Count == 0) return new Dictionary<string, (double, double)>();

        bool below = keyboardRect.Top < workArea.Top + workArea.Height / 2;

        var result = new Dictionary<string, (double left, double top)>(list.Count);

        if (list.Count == 1)
        {
            var p = list[0];
            double left = keyboardRect.Left + (keyboardRect.Width - p.Width) / 2;
            double top = below ? keyboardRect.Bottom + Gap : keyboardRect.Top - p.Height - Gap;
            result[p.Id] = ClampPosition(left, top, p.Width, p.Height, workArea);
            return result;
        }

        double totalWidth = list.Sum(p => p.Width) + Gap * (list.Count - 1);
        if (totalWidth <= workArea.Width)
        {
            double left0 = Math.Clamp(
                keyboardRect.Left + (keyboardRect.Width - totalWidth) / 2,
                workArea.Left, Math.Max(workArea.Left, workArea.Right - totalWidth));

            double tallest = list.Max(p => p.Height);
            double rowTop = below ? keyboardRect.Bottom + Gap : keyboardRect.Top - tallest - Gap;

            double cursorX = left0;
            foreach (var p in list)
            {
                result[p.Id] = (cursorX, below ? rowTop : rowTop + tallest - p.Height);
                cursorX += p.Width + Gap;
            }
            return result;
        }

        for (int i = 0; i < list.Count; i++)
        {
            var p = list[i];
            bool useRowSide = i == 0;
            double left = keyboardRect.Left + (keyboardRect.Width - p.Width) / 2;
            bool placeBelow = (below && useRowSide) || (!below && !useRowSide);
            double top = placeBelow ? keyboardRect.Bottom + Gap : keyboardRect.Top - p.Height - Gap;
            result[p.Id] = ClampPosition(left, top, p.Width, p.Height, workArea);
        }

        return result;
    }

    private static (double left, double top) ClampPosition(double left, double top, double width, double height, Rect workArea)
    {
        left = Math.Clamp(left, workArea.Left, Math.Max(workArea.Left, workArea.Right - width));
        top = Math.Clamp(top, workArea.Top, Math.Max(workArea.Top, workArea.Bottom - height));
        return (left, top);
    }
}
