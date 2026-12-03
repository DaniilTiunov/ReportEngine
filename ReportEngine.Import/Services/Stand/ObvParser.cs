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

        var starts = worksheet.RowsUsed()
            .Where(row => row.RowNumber() > allObvTitleRow &&
                          row.Cell("B").GetString().Trim().StartsWith("№ п/п", StringComparison.OrdinalIgnoreCase))
            .Select(row => row.RowNumber() - 1)
            .ToList();

        for (var i = 0; i < starts.Count; i++)
        {
            var endRow = i + 1 < starts.Count
                ? starts[i + 1] - 1
                : worksheet.LastRowUsed()!.RowNumber();
            var (obv, _) = ParseObv(worksheet, starts[i], endRow);
            if (!obv.IsEmpty())
                results.Add(obv);
        }

        return results;
    }

    private (ObvyazkaDto obv, int lastObvRow) ParseObv(IXLWorksheet worksheet, int obvStartRow, int endRow)
    {
        var result = new ObvyazkaDto();

        //вытаскиваем номер и тип обвязки
        var commonObvInfoRow = obvStartRow + 1;

        result.Number = worksheet.Cell(commonObvInfoRow, _obvCellConfig.ObvNumberColumn).Value.ToString();
        result.ObvType = worksheet.Cell(commonObvInfoRow, _obvCellConfig.ObvTypeColumn).Value.ToString();

        // Номер базовой обвязки находится в столбце G строки «Линия».
        var idCell = worksheet.Cell(obvStartRow + 4, _obvCellConfig.ObvyazkaIdColumn);
        if (!int.TryParse(idCell.GetString().Trim(), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out var obvyazkaId) || obvyazkaId <= 0)
        {
            throw new FormatException(
                $"На листе '{worksheet.Name}' в ячейке {idCell.Address} " +
                $"указан некорректный ID обвязки: '{idCell.GetString()}'. " +
                "Ожидается положительное целое число из справочника обвязок.");
        }

        result.ObvyazkaId = obvyazkaId;

        var sensorsStartRow = _excelAddressingService.FindSectionStartRowInRange(
            worksheet, "Датчики", obvStartRow, endRow);
        var sensorsEndRow = endRow;

        for (var row = obvStartRow + 4; row < sensorsStartRow; row++)
        {
            var component = _componentParser.ParseComponent(worksheet, row);
            switch (component.Purpose?.Trim())
            {
                case "Линия": result.Line = component; break;
                case "Арматура": result.Armature = component; break;
                case "Тройник": result.TreeSocket = component; break;
                case "КМЧ": result.KMCH = component; break;
                case "Дополнительные комплектующие":
                    ParseAdditionalComponents(worksheet, result, row + 2, sensorsStartRow - 1);
                    row = sensorsStartRow;
                    break;
            }
        }

        ParseSensors(worksheet, result, sensorsStartRow + 2, sensorsEndRow);

        return (result, sensorsEndRow);
    }


    private void ParseAdditionalComponents(IXLWorksheet worksheet, ObvyazkaDto target, int dataStartRow, int dataEndRow)
    {
        for (var row = dataStartRow; row <= dataEndRow; row++)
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
