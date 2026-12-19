using AegisSeeker.Core;

namespace AegisSeeker.Core.Tests;

public sealed class AegisSeekerSettingsStoreTests
{
    [Fact]
    public void Load_ReturnsAppDefaultsWhenSettingsDoNotExist()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new AegisSeekerSettingsStore(Path.Combine(directory, "settings.json"));

            var settings = store.Load();

            Assert.Equal(2, settings.PerformanceRefreshIntervalSeconds);
            Assert.Equal(90, settings.TimelineRetentionDays);
            Assert.True(settings.ShowInAppPerformanceAlerts);
            Assert.True(settings.ShowInAppSecurityAlerts);
            Assert.True(settings.PauseMonitoringWhenMinimized);
            Assert.False(settings.LaunchOnStartup);
            Assert.False(settings.MinimizeToTray);
            Assert.Equal("Dark", settings.Theme);
            Assert.True(settings.LocalAssistantEnabled);
            Assert.Equal("llama3.2", settings.LocalAssistantModel);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SaveAndLoad_PreservesValidatedPreferences()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new AegisSeekerSettingsStore(Path.Combine(directory, "settings.json"));
            var expected = new AegisSeekerSettings
            {
                PerformanceRefreshIntervalSeconds = 10,
                TimelineRetentionDays = 30,
                ShowInAppPerformanceAlerts = false,
                ShowInAppSecurityAlerts = false,
                PauseMonitoringWhenMinimized = false,
                GameModeEnabled = true,
                LaunchOnStartup = true,
                MinimizeToTray = true,
                Theme = "Light",
                LocalAssistantEnabled = false,
                LocalAssistantModel = "qwen2.5:3b"
            };

            store.Save(expected);

            Assert.Equal(expected, store.Load());
            Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData("Dark")]
    [InlineData("Light")]
    public void SaveAndLoad_PersistsSelectedTheme(string theme)
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new AegisSeekerSettingsStore(Path.Combine(directory, "settings.json"));

            store.Save(new AegisSeekerSettings { Theme = theme });

            Assert.Equal(theme, store.Load().Theme);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Load_ReportsInvalidPersistedSettingsInsteadOfSilentlyUsingDefaults()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var path = Path.Combine(directory, "settings.json");
            File.WriteAllText(path, """{"performanceRefreshIntervalSeconds":3}""");
            var store = new AegisSeekerSettingsStore(path);

            var exception = Assert.Throws<InvalidDataException>(() => store.Load());

            Assert.Contains("unsupported values", exception.Message);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData(3, 90, "llama3.2")]
    [InlineData(2, 14, "llama3.2")]
    [InlineData(2, 90, "model name")]
    public void Save_RejectsUnsupportedPreferences(int refreshSeconds, int retentionDays, string modelName)
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new AegisSeekerSettingsStore(Path.Combine(directory, "settings.json"));
            var settings = new AegisSeekerSettings
            {
                PerformanceRefreshIntervalSeconds = refreshSeconds,
                TimelineRetentionDays = retentionDays,
                LocalAssistantModel = modelName
            };

            Assert.ThrowsAny<ArgumentException>(() => store.Save(settings));
            Assert.False(File.Exists(Path.Combine(directory, "settings.json")));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void Save_RejectsUnsupportedTheme()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var store = new AegisSeekerSettingsStore(Path.Combine(directory, "settings.json"));

            Assert.Throws<ArgumentException>(() => store.Save(new AegisSeekerSettings { Theme = "System" }));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), $"aegis-seeker-settings-{Guid.NewGuid():N}");
        Directory.CreateDirectory(path);
        return path;
    }
}
