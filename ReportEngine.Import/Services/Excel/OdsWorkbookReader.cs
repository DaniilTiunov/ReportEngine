using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using ClosedXML.Excel;

namespace ReportEngine.Import.Services.Excel;

// Преобразует значения ODS в модель, которую используют существующие парсеры отчёта.
internal static class OdsWorkbookReader
{
    private static readonly XNamespace Office = "urn:oasis:names:tc:opendocument:xmlns:office:1.0";
    private static readonly XNamespace Table = "urn:oasis:names:tc:opendocument:xmlns:table:1.0";
    private static readonly XNamespace Text = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";

    public static XLWorkbook Read(ZipArchiveEntry content)
    {
        using var stream = content.Open();
        var document = XDocument.Load(stream);
        var spreadsheet = document.Root?.Element(Office + "body")?.Element(Office + "spreadsheet")
            ?? throw new FormatException("Файл не содержит таблицу OpenDocument.");
        var workbook = new XLWorkbook();
        try
        {
            foreach (var table in spreadsheet.Elements(Table + "table"))
            {
                var sheet = workbook.AddWorksheet((string?)table.Attribute(Table + "name"));
                var rowNumber = 1;
                foreach (var row in table.Descendants(Table + "table-row"))
                {
                    var rowRepeat = Repeat(row, "number-rows-repeated");
                    var columnNumber = 1;
                    foreach (var cell in row.Elements().Where(c =>
                                 c.Name == Table + "table-cell" || c.Name == Table + "covered-table-cell"))
                    {
                        var columnRepeat = Repeat(cell, "number-columns-repeated");
                        var value = ReadValue(cell);
                        if (!value.IsBlank)
                        {
                            if (rowNumber + (long)rowRepeat - 1 > XLHelper.MaxRowNumber ||
                                columnNumber + (long)columnRepeat - 1 > XLHelper.MaxColumnNumber)
                                throw new FormatException("Данные ODS выходят за допустимые границы листа.");
                            for (var r = 0; r < rowRepeat; r++)
                            for (var c = 0; c < columnRepeat; c++)
                                sheet.Cell(rowNumber + r, columnNumber + c).Value = value;
                        }
                        columnNumber = checked(columnNumber + columnRepeat);
                    }
                    rowNumber = checked(rowNumber + rowRepeat);
                }
            }
            return workbook;
        }
        catch
        {
            workbook.Dispose();
            throw;
        }
    }

    private static int Repeat(XElement element, string attribute)
    {
        var count = (int?)element.Attribute(Table + attribute) ?? 1;
        return count > 0 ? count : throw new FormatException("Некорректное число повторений в ODS.");
    }

    private static XLCellValue ReadValue(XElement cell)
    {
        var type = (string?)cell.Attribute(Office + "value-type");
        switch (type)
        {
            case "float":
            case "currency":
            case "percentage":
                return double.Parse((string)cell.Attribute(Office + "value")!, CultureInfo.InvariantCulture);
            case "date":
                // Парсер проекта принимает дату без времени в формате yyyy-MM-dd.
                return DateTime.Parse((string)cell.Attribute(Office + "date-value")!,
                    CultureInfo.InvariantCulture).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            case "boolean":
                return (bool)cell.Attribute(Office + "boolean-value")!;
            default:
                var text = string.Join("\n", cell.Elements(Text + "p").Select(ReadText));
                return text.Length == 0 ? Blank.Value : text;
        }
    }

    private static string ReadText(XElement element)
    {
        return string.Concat(element.Nodes().Select(node => node switch
        {
            XText text => text.Value,
            XElement child when child.Name == Text + "s" => new string(' ', (int?)child.Attribute(Text + "c") ?? 1),
            XElement child when child.Name == Text + "tab" => "\t",
            XElement child when child.Name == Text + "line-break" => "\n",
            XElement child => ReadText(child),
            _ => string.Empty
        }));
    }
}
