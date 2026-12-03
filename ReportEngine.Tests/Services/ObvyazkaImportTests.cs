using ClosedXML.Excel;
using Mapster;
using ReportEngine.App.Mapping.Import;
using ReportEngine.Domain.Entities;
using ReportEngine.Import.Services.Excel;
using ReportEngine.Import.Services.Stand;

namespace ReportEngine.Tests.Services;

[TestClass]
public class ObvyazkaImportTests
{
    [TestMethod]
    public void Parse_NewLayout_ReadsAdjacentObvyazkiWithoutTreeSocketOrAdditionalComponents()
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.AddWorksheet("Стенд1");
        worksheet.Cell("B25").Value = "ОБВЯЗКИ СТЕНДА";
        foreach (var start in new[] { 26, 36 })
        {
            worksheet.Cell(start, "B").Value = "ОБВЯЗКА 03";
            worksheet.Cell(start + 1, "B").Value = "№ п/п";
            worksheet.Cell(start + 1, "C").Value = start == 26 ? 1 : 2;
            worksheet.Cell(start + 1, "G").Value = "03";
            worksheet.Cell(start + 4, "B").Value = "Линия";
            worksheet.Cell(start + 4, "G").Value = 3;
            worksheet.Cell(start + 5, "B").Value = "Арматура";
            worksheet.Cell(start + 6, "B").Value = "КМЧ";
            worksheet.Cell(start + 6, "C").Value = "КМЧ М20х1,5";
            worksheet.Cell(start + 7, "B").Value = "Датчики";
            worksheet.Cell(start + 9, "B").Value = 1;
            worksheet.Cell(start + 9, "C").Value = "Датчик абсолютного давления";
        }

        var obvyazki = CreateParser().Parse(worksheet);

        Assert.AreEqual(2, obvyazki.Count);
        foreach (var obv in obvyazki)
        {
            Assert.AreEqual(3, obv.ObvyazkaId);
            Assert.AreEqual("КМЧ М20х1,5", obv.KMCH.Material);
            Assert.IsTrue(obv.TreeSocket.IsEmpty());
            Assert.AreEqual(0, obv.ObvAdditionalComponents.Count);
            Assert.AreEqual(1, obv.Sensors.Count);
        }
    }

    [TestMethod]
    public void ParseAndMap_PreservesCatalogIdSeparatelyFromNumberAndInstanceId()
    {
        using var workbook = new XLWorkbook();
        var worksheet = CreateWorksheet(workbook);
        worksheet.Cell("G50").Value = 42;
        worksheet.Cell("K46").Value = "Не ID";

        var dto = CreateParser().Parse(worksheet).Single();
        var config = new TypeAdapterConfig();
        new ObvyazkiMapper().Register(config);
        var entity = dto.Adapt<ObvyazkaInStand>(config);

        Assert.AreEqual(42, dto.ObvyazkaId);
        Assert.AreEqual(42, entity.ObvyazkaId);
        Assert.AreEqual("42", entity.ImageName);
        Assert.AreEqual(7, entity.NN);
        Assert.AreEqual(0, entity.Id);
        Assert.AreEqual("Тип обвязки", entity.ObvyazkaName);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("0")]
    [DataRow("-1")]
    [DataRow("abc")]
    [DataRow("1.5")]
    [DataRow("2147483648")]
    public void Parse_InvalidCatalogId_ReportsWorksheetAndCell(string value)
    {
        using var workbook = new XLWorkbook();
        var worksheet = CreateWorksheet(workbook);
        worksheet.Cell("G50").Value = value;

        var exception = Assert.ThrowsExactly<FormatException>(() => CreateParser().Parse(worksheet));

        StringAssert.Contains(exception.Message, "Стенд 1");
        StringAssert.Contains(exception.Message, "G50");
    }

    [TestMethod]
    public void Parse_MultipleObvyazki_ReadsIdFromEachStructureRow()
    {
        using var workbook = new XLWorkbook();
        var worksheet = CreateWorksheet(workbook);
        worksheet.Cell("G50").Value = 42;
        worksheet.Cell("G62").Value = 84;
        worksheet.Cell("B59").Value = "№ п/п";
        worksheet.Cell("C59").Value = 8;
        worksheet.Cell("G59").Value = "Вторая обвязка";
        worksheet.Cell("B68").Value = "Датчики";

        var obvyazki = CreateParser().Parse(worksheet);

        CollectionAssert.AreEqual(new[] { 42, 84 }, obvyazki.Select(obv => obv.ObvyazkaId).ToArray());
    }

    private static IXLWorksheet CreateWorksheet(XLWorkbook workbook)
    {
        var worksheet = workbook.AddWorksheet("Стенд 1");
        worksheet.Cell("B45").Value = "ОБВЯЗКИ СТЕНДА";
        worksheet.Cell("B47").Value = "№ п/п";
        worksheet.Cell("C47").Value = 7;
        worksheet.Cell("G47").Value = "Тип обвязки";
        worksheet.Cell("B56").Value = "Датчики";
        return worksheet;
    }

    private static ObvParser CreateParser()
    {
        var addressing = new ExcelAddressingService();
        return new ObvParser(addressing, new ComponentParser(addressing));
    }
}
