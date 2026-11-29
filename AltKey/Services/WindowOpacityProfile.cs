using AltKey.Models;

namespace AltKey.Services;

public static class WindowOpacityProfile
{
    public static double GetBaseOpacity(AppConfig config)
    {
        return config.ActiveOpacityEnabled
            ? ClampOpacity(config.OpacityActive)
            : 1.0;
    }

    public static double GetIdleOpacity(AppConfig config)
    {
        var baseOpacity = GetBaseOpacity(config);
        return config.IdleOpacityEnabled
            ? Math.Min(ClampOpacity(config.OpacityIdle), baseOpacity)
            : baseOpacity;
    }

    public static double GetIdleOpacityMaximum(AppConfig config) => GetBaseOpacity(config);

    public static bool ShouldStartIdleTimer(AppConfig config) => config.IdleOpacityEnabled;

    private static double ClampOpacity(double value) => Math.Clamp(value, 0.1, 1.0);
}
