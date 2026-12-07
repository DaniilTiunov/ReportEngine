using System.Text.Json.Serialization;

namespace ReportEngine.App.Services.Theming;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AppTheme
{
    Light,
    Dark,
    MangoParadise,
    BubbleGum
}
