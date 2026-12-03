using System.Globalization;
namespace ReportEngine.App.Mapping.Import;

internal static class ImportNumber
{
    public static decimal Decimal(string? value) => string.IsNullOrWhiteSpace(value) ? 0m :
        decimal.Parse(value.Trim().Replace(" ", "").Replace("\u00A0", "").Replace(',', '.'), CultureInfo.InvariantCulture);
    public static float Float(string? value) => (float)Decimal(value);
    public static int Int(string? value)
    {
        var number = Decimal(value);
        if (number != decimal.Truncate(number)) throw new FormatException($"Ожидается целое число: '{value}'.");
        return checked((int)number);
    }
}
