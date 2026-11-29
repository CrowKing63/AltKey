using AltKey.Models;
using AltKey.Services;
using System.IO;
using System.Text.Json;

namespace AltKey.Tests.HeaderButton;

public class HeaderButtonDefaultsTests
{
    [Fact]
    public void Load_fills_default_header_buttons_on_first_run()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"AltKey-HeaderButtonDefaults-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            var service = new ConfigService();

            Assert.Equal(HeaderButtonConfig.CreateDefaults().Count, service.Current.HeaderButtons.Count);
            Assert.All(service.Current.HeaderButtons, button => Assert.Equal(HeaderButtonKind.BuiltIn, button.Kind));

            var savedJson = File.ReadAllText(PathResolver.ConfigPath);
            var saved = JsonSerializer.Deserialize<AppConfig>(savedJson, JsonOptions.Default);
            Assert.Equal(HeaderButtonConfig.CreateDefaults().Count, saved?.HeaderButtons.Count);
        }
        finally
        {
            PathResolver.OverrideDataDir(null);
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Load_fills_default_header_buttons_when_file_has_empty_list()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"AltKey-HeaderButtonDefaults-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            var config = new AppConfig
            {
                HeaderButtons = []
            };
            File.WriteAllText(
                PathResolver.ConfigPath,
                JsonSerializer.Serialize(config, JsonOptions.Default));

            var service = new ConfigService();

            Assert.Equal(HeaderButtonConfig.CreateDefaults().Count, service.Current.HeaderButtons.Count);
        }
        finally
        {
            PathResolver.OverrideDataDir(null);
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }
}
