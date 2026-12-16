using System.Text.Json;

namespace AegisSeeker.Core;

public sealed class AegisSeekerSettingsStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };
    private readonly string _settingsPath;

    public AegisSeekerSettingsStore(string settingsPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(settingsPath);
        _settingsPath = Path.GetFullPath(settingsPath);
    }

    public AegisSeekerSettings Load()
    {
        string json;
        try
        {
            json = File.ReadAllText(_settingsPath);
        }
        catch (FileNotFoundException)
        {
            return new AegisSeekerSettings();
        }
        catch (DirectoryNotFoundException)
        {
            return new AegisSeekerSettings();
        }

        AegisSeekerSettings settings;
        try
        {
            settings = JsonSerializer.Deserialize<AegisSeekerSettings>(json, SerializerOptions)
                ?? throw new InvalidDataException("The settings file did not contain settings.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"The settings file is not valid JSON: {_settingsPath}", exception);
        }

        try
        {
            settings.Validate();
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException($"The settings file contains unsupported values: {_settingsPath}", exception);
        }

        return settings;
    }

    public void Save(AegisSeekerSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();

        var directory = Path.GetDirectoryName(_settingsPath)
            ?? throw new InvalidOperationException("The settings file must have a parent directory.");
        Directory.CreateDirectory(directory);

        var temporaryPath = $"{_settingsPath}.{Guid.NewGuid():N}.tmp";
        var json = JsonSerializer.Serialize(settings, SerializerOptions);
        try
        {
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _settingsPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
