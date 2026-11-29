using AltKey.Models;

namespace AltKey.Services;

public sealed class LayoutRepository : ILayoutRepository
{
    private readonly LayoutService _layoutService;
    private readonly ConfigService _configService;

    public LayoutRepository(LayoutService layoutService, ConfigService configService)
    {
        _layoutService = layoutService;
        _configService = configService;
        _layoutService.LayoutsChanged += () => LayoutsChanged?.Invoke();
    }

    public event Action? LayoutsChanged;

    public string DefaultLayoutName => _configService.Current.DefaultLayout;

    public bool IsBuiltin(string name) => LayoutService.IsBuiltin(name);

    public IReadOnlyList<string> GetAvailableLayouts() => _layoutService.GetAvailableLayouts();

    public LayoutConfig? TryLoad(string name, Action<Exception>? onError = null) =>
        _layoutService.TryLoad(name, onError);

    public void Save(string name, LayoutConfig config) => _layoutService.Save(name, config);

    public bool Delete(string name) => _layoutService.Delete(name);

    public bool IsLayoutMigrated(string name) => _layoutService.IsLayoutMigrated(name);
}

