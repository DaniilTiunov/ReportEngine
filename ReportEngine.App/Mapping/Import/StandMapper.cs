using Mapster;
using ReportEngine.App.Model.StandsModel;
using ReportEngine.Domain.Entities;
using ReportEngine.Import.Dto;

namespace ReportEngine.App.Mapping.Import;

public class StandMapper : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<ComponentDto, AdditionalEquipPurpose>()
            .Map(dest => dest.Quantity, src => ImportNumber.Float(src.Quantity))
            .Map(dest => dest.CostPerUnit, src => ImportNumber.Float(src.CostPerUnit))
            .Map(dest => dest.Weight, src => ImportNumber.Float(src.Weight))
            .Map(dest => dest.ExportDays, src => ImportNumber.Int(src.ExportDays));

        config.NewConfig<ComponentDto, ElectricalPurpose>()
            .Map(dest => dest.Quantity, src => ImportNumber.Float(src.Quantity))
            .Map(dest => dest.CostPerUnit, src => ImportNumber.Float(src.CostPerUnit))
            .Map(dest => dest.Weight, src => ImportNumber.Float(src.Weight))
            .Map(dest => dest.ExportDays, src => ImportNumber.Int(src.ExportDays));

        config.NewConfig<ComponentDto, DrainagePurpose>()
            .Map(dest => dest.Quantity, src => ImportNumber.Float(src.Quantity))
            .Map(dest => dest.CostPerUnit, src => ImportNumber.Float(src.CostPerUnit))
            .Map(dest => dest.Weight, src => ImportNumber.Float(src.Weight))
            .Map(dest => dest.ExportDays, src => ImportNumber.Int(src.ExportDays));

        config.NewConfig<FrameDto, FormedFrame>()
            .Map(dest => dest.Designe, src => src.Description)
            .Map(dest => dest.Width, src => ImportNumber.Float(src.Width))
            .Map(dest => dest.Height, src => ImportNumber.Float(src.Height))
            .Map(dest => dest.Depth, src => ImportNumber.Float(src.Depth))
            .Map(dest => dest.Weight, src => ImportNumber.Float(src.Weight));
        
        config.NewConfig<StandDto, StandModel>()
            .Map(dest => dest.Number, src => ImportNumber.Int(src.Number))
            .Map(dest => dest.Devices, src => ImportNumber.Int(src.Devices))
            .Map(dest => dest.Width, src => ImportNumber.Float(src.Width))
            .Map(dest => dest.Weight, src => ImportNumber.Float(src.Weight))
            .Map(dest => dest.StandSummCost, src => ImportNumber.Decimal(src.StandSummCost))
            .Map(
                dest => dest.AllAdditionalEquipPurposesInStand,
                src => src.AdditionalPurposes)
            .Map(
                dest => dest.AllElectricalPurposesInStand,
                src => src.ElectricalPurposes)
            .Map(
                dest => dest.AllDrainagePurposesInStand,
                src => src.DrainagePurposes)
            .Map(dest => dest.FramesInStand,
                src => src.Frames)
            .Map(
                dest => dest.ObvyazkiInStand,
                src => src.StandObvs);
    }
}