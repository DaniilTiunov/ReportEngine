using System.IO.Compression;
using ReportEngine.Import.Services.Excel;
using Mapster;
using ReportEngine.App.Mapping.Import;
using ReportEngine.App.Model;
using ReportEngine.App.Model.StandsModel;
using ReportEngine.Import.Dto;

namespace ReportEngine.Tests.Services;

[TestClass]
public class OdsImportTests
{
    [TestMethod]
    public void Map_DecimalTextForIntegerFields_PreservesNumbersAndDeliveryDays()
    {
        var config = new TypeAdapterConfig();
        new ProjectInfoMapper().Register(config);
        new StandMapper().Register(config);
        new ObvyazkiMapper().Register(config);
        var project = new ProjectInfoDto { Number = "1,00", StandCount = "11,00" }
            .Adapt<ProjectModel>(config);
        var stand = new StandDto
        {
            Number = "2,00", Devices = "4,00",
            ElectricalPurposes = [new ComponentDto { ExportDays = "21,00" }],
            StandObvs = [new ObvyazkaDto { Number = "1,00", ObvyazkaId = 3 }]
        }.Adapt<StandModel>(config);

        Assert.AreEqual(1, project.Number);
        Assert.AreEqual(11, project.StandCount);
        Assert.AreEqual(2, stand.Number);
        Assert.AreEqual(4, stand.Devices);
        Assert.AreEqual(21, stand.AllElectricalPurposesInStand.Single().ExportDays);
        Assert.AreEqual(1, stand.ObvyazkiInStand.Single().NN);
        Assert.AreEqual("3", stand.ObvyazkiInStand.Single().ImageName);
    }

    [TestMethod]
    [DataRow(".ods")]
    [DataRow(".xlsx")]
    public async Task OpenOds_PreservesValuesRepeatsAndCachedFormulaRegardlessOfExtension(string extension)
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + extension);
        try
        {
            using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            using (var writer = new StreamWriter(zip.CreateEntry("content.xml").Open()))
            {
                writer.Write("""
                    <office:document-content xmlns:office="urn:oasis:names:tc:opendocument:xmlns:office:1.0"
                      xmlns:table="urn:oasis:names:tc:opendocument:xmlns:table:1.0"
                      xmlns:text="urn:oasis:names:tc:opendocument:xmlns:text:1.0">
                      <office:body><office:spreadsheet><table:table table:name="Стенд1">
                        <table:table-row table:number-rows-repeated="2"><table:table-cell/></table:table-row>
                        <table:table-row>
                          <table:table-cell table:number-columns-repeated="2"/>
                          <table:table-cell office:value-type="float" office:value="1.2"><text:p>1,20</text:p></table:table-cell>
                          <table:covered-table-cell/>
                          <table:table-cell office:value-type="string"><text:p>03</text:p></table:table-cell>
                          <table:table-cell office:value-type="float" office:value="6" table:formula="of:=2*3"/>
                          <table:table-cell office:value-type="date" office:date-value="2026-12-03"/>
                          <table:table-cell office:value-type="string"><text:p>А<text:s text:c="2"/><text:span>Б</text:span></text:p><text:p>В</text:p></table:table-cell>
                          <table:table-cell office:value-type="float" office:value="3" table:number-columns-repeated="2"/>
                        </table:table-row>
                        <table:table-row table:number-rows-repeated="1048573"><table:table-cell table:number-columns-repeated="16384"/></table:table-row>
                      </table:table></office:spreadsheet></office:body>
                    </office:document-content>
                    """);
            }

            using var workbook = await new FileService().OpenFileAsXlwAsync(path);
            var sheet = workbook.Worksheet("Стенд1");
            Assert.AreEqual(1.2, sheet.Cell("C3").GetDouble());
            Assert.IsTrue(sheet.Cell("D3").IsEmpty());
            Assert.AreEqual("03", sheet.Cell("E3").GetString());
            Assert.AreEqual(6, sheet.Cell("F3").GetDouble());
            Assert.AreEqual("2026-12-03", sheet.Cell("G3").GetString());
            Assert.AreEqual("А  Б\nВ", sheet.Cell("H3").GetString());
            Assert.AreEqual(3, sheet.Cell("J3").GetDouble());
            Assert.AreEqual(3, sheet.LastRowUsed()!.RowNumber());
        }
        finally
        {
            File.Delete(path);
        }
    }
}
