using AltKey.Models;

namespace AltKey.Tests.AiLocal;

public class AppConfigAiBackendTests
{
    [Fact]
    public void NewConfig_defaults_aiBackend_to_local()
    {
        var config = new AppConfig();
        Assert.Equal("local", config.AiBackend);
    }

    [Fact]
    public void NewConfig_defaults_localIdleUnload_to_10_minutes()
    {
        var config = new AppConfig();
        Assert.Equal(10, config.AiLocalIdleUnloadMinutes);
    }
}
