using ClosedXML.Excel;
using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using ReportEngine.Import.Abstractions;

namespace ReportEngine.Import.Services.Excel;

public class FileService : IFileService
{
    public Task<XLWorkbook> OpenFileAsXlwAsync(string filename)
    {
        return Task.Run(() => Path.GetExtension(filename).Equals(".ods", StringComparison.OrdinalIgnoreCase)
            ? ReadOds(filename) : new XLWorkbook(filename));
    }

    // Парсеры работают с данными листов; оформление ODS для импорта не требуется.
    private static XLWorkbook ReadOds(string filename)
    {
        using var archive = ZipFile.OpenRead(filename);
        using var stream = (archive.GetEntry("content.xml")
            ?? throw new FormatException("В отчёте ODS отсутствует content.xml.")).Open();
        var document = XDocument.Load(stream);
        XNamespace table = "urn:oasis:names:tc:opendocument:xmlns:table:1.0";
        XNamespace text = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";
        XNamespace office = "urn:oasis:names:tc:opendocument:xmlns:office:1.0";
        var workbook = new XLWorkbook();
        try
        {
            foreach (var sheet in document.Descendants(table + "table"))
            {
                var target = workbook.AddWorksheet((string?)sheet.Attribute(table + "name"));
                var rowNumber = 1;
                foreach (var row in sheet.Elements(table + "table-row"))
                {
                    var rowRepeat = (int?)row.Attribute(table + "number-rows-repeated") ?? 1;
                    var column = 1;
                    foreach (var cell in row.Elements())
                    {
                        var repeat = (int?)cell.Attribute(table + "number-columns-repeated") ?? 1;
                        var number = (string?)cell.Attribute(office + "value");
                        var value = string.Join("\n", cell.Elements(text + "p").Select(p => p.Value));
                        if (number != null || !string.IsNullOrEmpty(value))
                        {
                            if (rowRepeat < 1 || repeat < 1 || (long)column + repeat - 1 > 16384 || (long)rowNumber + rowRepeat - 1 > 1048576)
                                throw new FormatException("Данные ODS выходят за границы листа Excel.");
                            for (var r = 0; r < rowRepeat; r++)
                                for (var c = 0; c < repeat; c++)
                                {
                                    var destination = target.Cell(rowNumber + r, column + c);
                                    if (number != null) destination.Value = double.Parse(number, CultureInfo.InvariantCulture);
                                    else destination.Value = value;
                                }
                        }
                        column = checked(column + repeat);
                    }
                    rowNumber = checked(rowNumber + rowRepeat);
                }
            }
            return workbook;
        }
        catch { workbook.Dispose(); throw; }
    }
}
