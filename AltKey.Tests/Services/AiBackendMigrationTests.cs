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
                  "ai_endpoint": "http:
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
    // ai_backend 키가 없고 엔드포인트도 비어 있으면 새 기본값 "local"이 적용되는지 확인합니다.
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
    // ai_backend 키가 명시적으로 저장되어 있으면(어떤 값이든) 그대로 유지되는지 확인합니다.
    public void Load_explicit_ai_backend_is_untouched()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"AltKey-AiBackendMigration-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        try
        {
            PathResolver.OverrideDataDir(tempDir);

            // 엔드포인트가 있어도 키가 명시되어 있으면 마이그레이션이 개입하지 않아야 합니다.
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
