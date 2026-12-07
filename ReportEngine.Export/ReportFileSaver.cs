using ClosedXML.Excel;
using ReportEngine.Domain.Entities;
using ReportEngine.Export.ExcelWork;
using ReportEngine.Shared.Services.Options;

namespace ReportEngine.Export;

public class ReportFileSaver
{
    private readonly ReportEngineConfigService _configService;

    protected ReportFileSaver(ReportEngineConfigService configService)
    {
        _configService = configService;
    }

    protected virtual string ReportName { get; }

    protected virtual string FileExtension => "xlsx";

    protected virtual string GetFileName(ProjectInfo project)
    {
        return ExcelReportHelper.CreateReportName(
            $"{project.Object}_{ReportName}",
            FileExtension);
    }

    protected void SaveFile(ProjectInfo project, IXLWorkbook workbook)
    {
        var path = Path.Combine(
            _configService.GetSaveReportDirectory(),
            GetFileName(project));

        workbook.SaveAs(path);
    }
}