using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

public class ContractPlantHelicopter(CityVilleDbContext context) : AmfService<ContractPlantHelicopterRequest>
{
    public override async Task<ASObject> HandlePacket(ContractPlantHelicopterRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var contract = GameSettingsManager.Instance.GetItem(request.ExtraData.ContractName) ?? throw new Exception($"Can't find contract {request.ExtraData.ContractName}");
        var targetIds = request.ExtraData.TargetInfo.Keys.Select(int.Parse).ToList();
        var objectIds = targetIds.Append(request.ObjectId).ToList();
        var globalTableProviders = GameSettingsManager.Instance.GetGlobalTableProviders();

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => objectIds.Contains(o.WorldFlatId) || objectIds.Contains(o.TempId) || globalTableProviders.Contains(o.ItemName) || o.EnergyModifier > 0))
            .ThenInclude(x => x.FranchiseLocation)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => objectIds.Contains(o.WorldFlatId) || objectIds.Contains(o.TempId) || globalTableProviders.Contains(o.ItemName) || o.EnergyModifier > 0))
            .ThenInclude(x => x.Workers)
            .Include(x => x.InventoryItems)
            .Include(x => x.SeenFlags)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Masteries)
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.FeatureRollCounters)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();
        var heliport = world.GetBuildingByClientId(request.ObjectId);

        var heliportItem = GameSettingsManager.Instance.GetItem(heliport.ItemName) ?? throw new Exception($"Can't find game item for {heliport.ItemName}");

        if (heliportItem.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("contractPlantHelicopter") is null)
        {
            throw new Exception($"No contractPlantHelicopter mechanic found for {heliport.ItemName} in game mode {request.GameMode}");
        }

        player.DispatchHelicopter(world, heliport, heliportItem, contract, targetIds, ServerUtils.GetActionTime(request.ExtraData.ClientEnqueueTime));

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class ContractPlantHelicopterRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(2)] public string GameMode { get; set; } = string.Empty;
    [AmfParam(3)] public ContractPlantHelicopterExtraData ExtraData { get; set; } = new();
}

public class ContractPlantHelicopterExtraData
{
    [AmfParam("contractName")] public string ContractName { get; set; } = string.Empty;
    [AmfParam("targetInfo")] public ASObject TargetInfo { get; set; } = [];
    [AmfParam("clientEnqueueTime")] public long? ClientEnqueueTime { get; set; }
}

public class ContractPlantHelicopterRequestValidator : AbstractValidator<ContractPlantHelicopterRequest>
{
    public ContractPlantHelicopterRequestValidator()
    {
        RuleFor(x => x.GameMode).NotEmpty().MaximumLength(64);
        RuleFor(x => x.ExtraData.ContractName).NotEmpty().MaximumLength(64);
        RuleFor(x => x.ExtraData.TargetInfo.Keys).NotEmpty().Must(keys => keys.Count <= 10 && keys.All(key => int.TryParse(key, out _)));
    }
}
