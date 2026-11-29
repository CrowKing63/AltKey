using AltKey.Models;

namespace AltKey.Services;

public interface ILayoutRepository
{
    event Action? LayoutsChanged;

    string DefaultLayoutName { get; }

    bool IsBuiltin(string name);

    IReadOnlyList<string> GetAvailableLayouts();

    LayoutConfig? TryLoad(string name, Action<Exception>? onError = null);

    bool IsLayoutMigrated(string name);

    void Save(string name, LayoutConfig config);

    bool Delete(string name);
}

