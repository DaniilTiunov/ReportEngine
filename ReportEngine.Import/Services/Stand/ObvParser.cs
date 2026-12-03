using ClosedXML.Excel;
using ReportEngine.Import.Configuration;
using ReportEngine.Import.Dto;
using ReportEngine.Import.Services.Excel;

namespace ReportEngine.Import.Services.Stand;

public class ObvParser
{
    private readonly string _categoryName = "ОБВЯЗКИ СТЕНДА";

    private readonly ComponentParser _componentParser;

    private readonly ExcelAddressingService _excelAddressingService;
    private readonly ObvCellConfig _obvCellConfig = new();


    public ObvParser(ExcelAddressingService excelAddressingService, ComponentParser componentParser)
    {
        _excelAddressingService = excelAddressingService;
        _componentParser = componentParser;
    }

    public List<ObvyazkaDto> Parse(IXLWorksheet worksheet)
    {
        var results = new List<ObvyazkaDto>();

        var allObvTitleRow = _excelAddressingService.FindSectionStartRow(worksheet, _categoryName);

        var lastRow = worksheet.LastRowUsed()?.RowNumber() ?? allObvTitleRow;
        var headers = Enumerable.Range(allObvTitleRow + 1, lastRow - allObvTitleRow)
            .Where(row => worksheet.Cell(row, "B").GetString().Trim()
                .StartsWith("Обвязка ", StringComparison.OrdinalIgnoreCase)).ToList();
        for (var i = 0; i < headers.Count; i++)
        {
            var endRow = i + 1 < headers.Count ? headers[i + 1] - 1 : lastRow;
            var obv = ParseObv(worksheet, headers[i], endRow);
            if (!obv.IsEmpty()) results.Add(obv);
        }

        return results;
    }

    private ObvyazkaDto ParseObv(IXLWorksheet worksheet, int obvStartRow, int endRow)
    {
        var result = new ObvyazkaDto
        {
            Number = worksheet.Cell(obvStartRow + 1, _obvCellConfig.ObvNumberColumn).GetString(),
            ObvType = worksheet.Cell(obvStartRow + 1, _obvCellConfig.ObvTypeColumn).GetString()
        };
        var sensorsRow = Enumerable.Range(obvStartRow + 2, Math.Max(0, endRow - obvStartRow - 1))
            .FirstOrDefault(row => worksheet.Cell(row, "B").GetString().Trim()
                .Equals("Датчики", StringComparison.OrdinalIgnoreCase));
        if (sensorsRow == 0)
            throw new FormatException($"На листе '{worksheet.Name}' у обвязки в строке {obvStartRow} не найден раздел датчиков.");

        // Отсутствующие позиции не занимают строк: состав читается по назначению.
        for (var row = obvStartRow + 4; row < sensorsRow; row++)
        {
            var component = _componentParser.ParseComponent(worksheet, row);
            switch (component.Purpose?.Trim().ToUpperInvariant())
            {
                case "ЛИНИЯ": result.Line = component; break;
                case "АРМАТУРА": result.Armature = component; break;
                case "ТРОЙНИК": result.TreeSocket = component; break;
                case "КМЧ": result.KMCH = component; break;
                default:
                    if (!component.IsEmpty()) result.ObvAdditionalComponents.Add(component);
                    break;
            }
        }
        ParseSensors(worksheet, result, sensorsRow + 2, endRow);
        return result;
    }

    private void ParseSensors(IXLWorksheet worksheet, ObvyazkaDto target, int dataStartRow, int dataEndRow)
    {
        for (var row = dataStartRow; row <= dataEndRow; row++)
        {
            var parsedSensor = ParseSensor(worksheet, row);

            if (parsedSensor is null || parsedSensor.IsEmpty())
                continue;

            target.Sensors.Add(parsedSensor);
        }
    }


    private ObvSensorDto ParseSensor(IXLWorksheet worksheet, int row)
    {
        return new ObvSensorDto
        {
            Number = worksheet.Cell(row, _obvCellConfig.SensorNumberColumn).Value.ToString(),
            SensorType = worksheet.Cell(row, _obvCellConfig.SensorTypeColumn).Value.ToString(),
            KKS = worksheet.Cell(row, _obvCellConfig.SensorKKSColumn).Value.ToString(),
            MarkPlus = worksheet.Cell(row, _obvCellConfig.SensorMarkPlusColumn).Value.ToString(),
            MarkMinus = worksheet.Cell(row, _obvCellConfig.SensorMarkMinusColumn).Value.ToString(),
            Description = worksheet.Cell(row, _obvCellConfig.SensorDescriptionColumn).Value.ToString()
        };
    }

}
