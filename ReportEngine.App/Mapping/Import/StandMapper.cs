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
            .Map(dest => dest.ExportDays, src => ImportNumber.ParseInteger(src.ExportDays));
        config.NewConfig<ComponentDto, ElectricalPurpose>()
            .Map(dest => dest.ExportDays, src => ImportNumber.ParseInteger(src.ExportDays));
        config.NewConfig<ComponentDto, DrainagePurpose>()
            .Map(dest => dest.ExportDays, src => ImportNumber.ParseInteger(src.ExportDays));

        config.NewConfig<FrameDto, FormedFrame>()
            .Map(dest => dest.Designe, src => src.Description)
            .Map(dest => dest.Width, src => ImportNumber.Float(src.Width))
            .Map(dest => dest.Height, src => ImportNumber.Float(src.Height))
            .Map(dest => dest.Depth, src => ImportNumber.Float(src.Depth))
            .Map(dest => dest.Weight, src => ImportNumber.Float(src.Weight));
        
        config.NewConfig<StandDto, StandModel>()
            .Map(dest => dest.Number, src => ImportNumber.ParseInteger(src.Number) ?? 0)
            .Map(dest => dest.Devices, src => ImportNumber.ParseInteger(src.Devices) ?? 0)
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
