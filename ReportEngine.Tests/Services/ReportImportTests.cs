using ClosedXML.Excel;
using ReportEngine.Import.Services.Excel;
using ReportEngine.Import.Services.Project;
using ReportEngine.Import.Services.Report;
using ReportEngine.Import.Services.Stand;
using ReportEngine.Import.Abstractions;

namespace ReportEngine.Tests.Services;

[TestClass]
public class ReportImportTests
{
    [TestMethod]
    public async Task Parse_ProjectLast_ImportsFirstStandAndOptionalDrainage()
    {
        var workbook = new XLWorkbook();
        var stand = workbook.AddWorksheet("Стенд1");
        stand.Cell("B1").Value = "KKS";
        stand.Cell("C3").Value = 1;
        stand.Cell("B8").Value = "ЭЛЕКТРИЧЕСКИЕ КОМПОНЕНТЫ";
        stand.Cell("B10").Value = "Кабель";
        stand.Cell("B14").Value = "ДОПОЛНИТЕЛЬНЫЕ КОМПЛЕКТУЮЩИЕ И МЕТИЗЫ";
        stand.Cell("B16").Value = "Хомут";
        stand.Cell("B21").Value = "РАМЫ";
        stand.Cell("B22").Value = "Наименование";
        stand.Cell("B23").Value = "Рама 400";
        stand.Cell("B25").Value = "ОБВЯЗКИ СТЕНДА";
        var project = workbook.AddWorksheet("Проект");
        project.Cell("B1").Value = "Заказчик";
        project.Cell("C3").Value = 12;
        var addressing = new ExcelAddressingService();
        var components = new ComponentParser(addressing);
        var parser = new ReportParser(new WorkbookFile(workbook), new ProjectInfoParser(),
            new StandParser(components, new FrameParser(addressing), new ObvParser(addressing, components)));
        var report = await parser.Parse("unused.ods");
        Assert.AreEqual("Заказчик", report.ProjectInfo.Company);
        Assert.AreEqual("12", report.ProjectInfo.Number);
        var dto = report.Stands.Single();
        Assert.AreEqual("KKS", dto.KKSCode);
        Assert.AreEqual("Кабель", dto.ElectricalPurposes.Single().Purpose);
        Assert.AreEqual("Хомут", dto.AdditionalPurposes.Single().Purpose);
        Assert.IsEmpty(dto.DrainagePurposes);
        Assert.AreEqual("Рама 400", dto.Frames.Single().Name);
    }

    [TestMethod]
    public async Task Parse_SourceOds_MapsCompleteReport()
    {
        var source = Environment.GetEnvironmentVariable("REPORT_IMPORT_SAMPLE");
        if (string.IsNullOrEmpty(source))
        {
            Assert.Inconclusive("Задайте REPORT_IMPORT_SAMPLE для проверки исходного отчёта.");
            return;
        }
        var addressing = new ExcelAddressingService();
        var components = new ComponentParser(addressing);
        var parser = new ReportParser(new FileService(), new ProjectInfoParser(),
            new StandParser(components, new FrameParser(addressing), new ObvParser(addressing, components)));
        var report = await parser.Parse(source);
        Assert.HasCount(3, report.Stands);
        CollectionAssert.AreEqual(new[] { 1, 3, 2 }, report.Stands.Select(s => s.StandObvs.Count).ToArray());
        Assert.IsEmpty(report.Stands[0].DrainagePurposes);
        Assert.HasCount(4, report.Stands[1].DrainagePurposes);
        Assert.AreEqual("04", report.Stands[0].StandObvs.Single().ObvType);
        Assert.AreEqual("07 НЕРЖ", report.Stands[2].StandObvs[0].ObvType);
        Assert.AreEqual("КМЧ", report.Stands[0].StandObvs[0].KMCH.Purpose);
        var config = new Mapster.TypeAdapterConfig();
        new ReportEngine.App.Mapping.Import.ObvyazkiMapper().Register(config);
        new ReportEngine.App.Mapping.Import.StandMapper().Register(config);
        new ReportEngine.App.Mapping.Import.ProjectInfoMapper().Register(config);
        var mapper = new MapsterMapper.Mapper(config);
        var stands = mapper.Map<List<ReportEngine.App.Model.StandsModel.StandModel>>(report.Stands);
        var project = mapper.Map<ReportEngine.App.Model.ProjectModel>(report.ProjectInfo);
        Assert.AreEqual(1, stands[0].Number);
        Assert.AreEqual(400f, stands[0].Width);
        Assert.AreEqual(1.2f, stands[0].ObvyazkiInStand.Single().MaterialLineCount);
        Assert.AreEqual("04", stands[0].ObvyazkiInStand.Single().ObvyazkaName);
        Assert.AreEqual(91359.10m, project.Cost);
    }

    private sealed class WorkbookFile(XLWorkbook workbook) : IFileService
    {
        public Task<XLWorkbook> OpenFileAsXlwAsync(string filename) => Task.FromResult(workbook);
    }
}
