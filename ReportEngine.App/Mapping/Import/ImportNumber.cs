using System.Globalization;

namespace ReportEngine.App.Mapping.Import;

internal static class ImportNumber
{
    public static int? ParseInteger(string? value) => string.IsNullOrWhiteSpace(value)
        ? null
        : int.Parse(value.Trim().Replace(',', '.'),
            NumberStyles.Integer | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);
}
