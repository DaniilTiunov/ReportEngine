using System.Text.Json.Serialization;

namespace ReportEngine.Contracts.Messages.Arguments;

public record OpenProjectArguments(
    [property: JsonPropertyName("projectId")]
    int ProjectId);
