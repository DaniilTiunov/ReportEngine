using ClosedXML.Excel;
using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using ReportEngine.Import.Abstractions;
using System.IO.Compression;

namespace ReportEngine.Import.Services.Excel;

public class FileService : IFileService
{
    public Task<XLWorkbook> OpenFileAsXlwAsync(string filename)
    {
        return await Task.Run(() =>
        {
            using var archive = ZipFile.OpenRead(filename);
            return archive.GetEntry("content.xml") is { } content
                ? OdsWorkbookReader.Read(content)
                : new XLWorkbook(filename);
        });
    }
}
