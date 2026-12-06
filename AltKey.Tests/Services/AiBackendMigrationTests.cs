using AltKey.Services;
using System.IO;

namespace AltKey.Tests.Services;

public class AiBackendMigrationTests
{
    [Fact]
    public void Load_legacy_config_with_endpoint_keeps_api_backend()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"AltKey-AiBackendMigration-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            File.WriteAllText(
                PathResolver.ConfigPath,
                """
                {
                  "ai_endpoint": "http://localhost:11434"
                }
                """);

            var service = new ConfigService();

            Assert.Equal("api", service.Current.AiBackend);
        }
        finally
        {
            PathResolver.OverrideDataDir(null);
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Load_legacy_config_without_endpoint_uses_local_default()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"AltKey-AiBackendMigration-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            File.WriteAllText(PathResolver.ConfigPath, "{}");

            var service = new ConfigService();

            Assert.Equal("local", service.Current.AiBackend);
        }
        finally
        {
            PathResolver.OverrideDataDir(null);
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Load_explicit_ai_backend_is_untouched()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"AltKey-AiBackendMigration-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            File.WriteAllText(
                PathResolver.ConfigPath,
                """
                {
                  "ai_backend": "api",
                  "ai_endpoint": "http://localhost:11434"
                }
                """);

            var service = new ConfigService();

            Assert.Equal("api", service.Current.AiBackend);
        }
        finally
        {
            PathResolver.OverrideDataDir(null);
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }
}
