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
    public void ParseAndMap_UsesNameAndVariableStructureWithoutCatalogId()
    {
        using var workbook = new XLWorkbook();
        var worksheet = CreateWorksheet(workbook);
        var dto = CreateParser().Parse(worksheet).Single();
        var config = new TypeAdapterConfig();
        new ObvyazkiMapper().Register(config);
        var entity = dto.Adapt<ObvyazkaInStand>(config);

        Assert.AreEqual(0, entity.ObvyazkaId);
        Assert.AreEqual(1, entity.NN);
        Assert.AreEqual("04", entity.ObvyazkaName);
        Assert.AreEqual("Труба", entity.MaterialLine);
        Assert.AreEqual("КМЧ материал", entity.KMCH);
        Assert.IsNull(entity.Armature);
        Assert.IsNull(entity.TreeSocket);
        Assert.AreEqual("KKS-1", entity.FirstSensorKKS);
    }

    [TestMethod]
    public void Parse_AdjacentObvyazki_KeepsSensorsWithinTheirSection()
    {
        using var workbook = new XLWorkbook();
        var sheet = CreateWorksheet(workbook);
        sheet.Cell("B35").Value = "Обвязка 07 нерж";
        sheet.Cell("C36").Value = 2;
        sheet.Cell("G36").Value = "07 нерж";
        sheet.Cell("B39").Value = "Линия";
        sheet.Cell("C39").Value = "Другая труба";
        sheet.Cell("B40").Value = "Датчики";
        sheet.Cell("B42").Value = 1;
        sheet.Cell("D42").Value = "KKS-2";
        var result = CreateParser().Parse(sheet);
        Assert.HasCount(2, result);
        Assert.AreEqual("KKS-1", result[0].Sensors.Single().KKS);
        Assert.AreEqual("KKS-2", result[1].Sensors.Single().KKS);
        Assert.AreEqual("07 нерж", result[1].ObvType);
    }

    [TestMethod]
    public void Parse_MissingSensorsSection_ReportsSheet()
    {
        using var workbook = new XLWorkbook();
        var sheet = CreateWorksheet(workbook);
        sheet.Cell("B32").Clear();
        var exception = Assert.ThrowsExactly<FormatException>(() => CreateParser().Parse(sheet));
        StringAssert.Contains(exception.Message, "Стенд 1");
    }

    private static IXLWorksheet CreateWorksheet(XLWorkbook workbook)
    {
        var sheet = workbook.AddWorksheet("Стенд 1");
        sheet.Cell("B25").Value = "ОБВЯЗКИ СТЕНДА";
        sheet.Cell("B26").Value = "Обвязка 04";
        sheet.Cell("C27").Value = 1;
        sheet.Cell("G27").Value = "04";
        sheet.Cell("B30").Value = "Линия";
        sheet.Cell("C30").Value = "Труба";
        sheet.Cell("B31").Value = "КМЧ";
        sheet.Cell("C31").Value = "КМЧ материал";
        sheet.Cell("B32").Value = "Датчики";
        sheet.Cell("B34").Value = 1;
        sheet.Cell("D34").Value = "KKS-1";
        return sheet;
    }

    private static ObvParser CreateParser()
    {
        var addressing = new ExcelAddressingService();
        return new ObvParser(addressing, new ComponentParser(addressing));
    }
}
