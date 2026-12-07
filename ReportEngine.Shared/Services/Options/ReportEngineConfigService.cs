using System.Text.Json;
using Microsoft.Extensions.Options;
using ReportEngine.Shared.Config.Directory;
using ReportEngine.Shared.Config.Models;

namespace ReportEngine.Shared.Services.Options;

public class ReportEngineConfigService
{
    private readonly string _configFilePath;
    private readonly IOptions<ReportEngineConfig> _options;

    public ReportEngineConfigService(IOptions<ReportEngineConfig> options)
    {
        _options = options;
        _configFilePath = DirectoryHelper.GetConfigPath();
    }

    public IOptions<ReportEngineConfig> GetOptions()
    {
        return _options;
    }

    public string GetConnectionString()
    {
        return _options.Value.ConnectionStrings.DefaultConnection;
    }

    public string GetSqlLiteConnectionString()
    {
        return _options.Value.ConnectionStrings.SqliteConnectionString;
    }

    public string GetDatabaseMode()
    {
        return _options.Value.DatabaseSettings.DatabaseMode;
    }

    public string GetSaveReportDirectory()
    {
        return _options.Value.PathSettings.SaveReportDirectory;
    }

    public string GetTheme()
    {
        return _options.Value.Theme;
    }

    public ReportEngineConfig GetSettings()
    {
        return _options.Value;
    }

    public void SetDatabaseMode(string newDatabaseMode)
    {
        UpdateConfig(settings => settings.DatabaseSettings.DatabaseMode = newDatabaseMode);
    }

    public void SetConnectionString(string newConnectionString)
    {
        UpdateConfig(settings => settings.ConnectionStrings.DefaultConnection = newConnectionString);
    }

    public void SetSaveReportDirectory(string newSaveReportDirectory)
    {
        UpdateConfig(settings => settings.PathSettings.SaveReportDirectory = newSaveReportDirectory);
    }

    public void SetTheme(string newTheme)
    {
        UpdateConfig(settings => settings.Theme = newTheme);
    }

    private void UpdateConfig(Action<ReportEngineConfig> updateAction)
    {
        var json = File.ReadAllText(_configFilePath);
        var settings = JsonSerializer.Deserialize<ReportEngineConfig>(json) ?? new ReportEngineConfig();
        var newJson = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_configFilePath, newJson);
        updateAction(_options.Value);
    }
}