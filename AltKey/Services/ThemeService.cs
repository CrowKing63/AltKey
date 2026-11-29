using System.Linq;
using System.Windows;
using Microsoft.Win32;
using WpfApp = System.Windows.Application;

namespace AltKey.Services;

public class ThemeService
{
    private readonly ConfigService _configService;
    private ResourceDictionary? _currentThemeDict;
    private ResourceDictionary? _currentMaterialDict;

    public ThemeService(ConfigService configService)
    {
        _configService = configService;

        SystemParameters.StaticPropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(SystemParameters.HighContrast)
                || e.PropertyName == "WindowGlassColor")
            {
                if (_configService.Current.Theme == "system")
                    Apply("system");
            }
        };
    }

    public void Apply(string theme)
    {
        var resolved = theme == "system" ? DetectSystemTheme() : theme;
        var material = _configService.Current.Material;

        var merged = WpfApp.Current.Resources.MergedDictionaries;
        if (_currentThemeDict is not null)
            merged.Remove(_currentThemeDict);
        if (_currentMaterialDict is not null)
            merged.Remove(_currentMaterialDict);
        _currentThemeDict = null;
        _currentMaterialDict = null;

        foreach (var file in ResolveResourceFiles(resolved, material))
        {
            var dict = LoadDictionary(file);
            if (dict is null) continue;
            merged.Add(dict);
            if (file.EndsWith("Material.xaml"))
                _currentMaterialDict = dict;
            else
                _currentThemeDict = dict;
        }
    }

    public static IReadOnlyList<string> ResolveResourceFiles(string resolvedTheme, string material)
    {
        var themeFile = $"{resolvedTheme}Theme.xaml";

        if (resolvedTheme == "HighContrast")
            return [themeFile];

        return material switch
        {
            "plastic" => [themeFile, $"{resolvedTheme}PlasticMaterial.xaml"],
            "metal"   => [themeFile, $"{resolvedTheme}MetalMaterial.xaml"],
            "wood"    => [themeFile, $"{resolvedTheme}WoodMaterial.xaml"],
            _         => [themeFile]
        };
    }

    private static ResourceDictionary? LoadDictionary(string fileName)
    {
        try
        {
            return new ResourceDictionary
            {
                Source = new Uri($"pack://application:,,,/AltKey;component/Themes/{fileName}",
                                UriKind.Absolute)
            };
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static string DetectSystemTheme()
    {
        if (SystemParameters.HighContrast)
            return "HighContrast";
        
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            var val = key?.GetValue("AppsUseLightTheme");
            return val is int i && i == 0 ? "Dark" : "Light";
        }
        catch
        {
            return "Dark";
        }
    }
}
