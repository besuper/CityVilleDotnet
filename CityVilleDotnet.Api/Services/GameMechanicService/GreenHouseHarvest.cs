using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Api.Pages;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

public class GreenHouseHarvest(CityVilleDbContext context, IConfiguration configuration) : AmfService<GreenHouseHarvestRequest>
{
    public override async Task<ASObject> HandlePacket(GreenHouseHarvestRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var globalTableProviders = GameSettingsManager.Instance.GetGlobalTableProviders();
        var hubNames = GameSettingsManager.Instance.GetPreyGroups().SelectMany(x => x.GetHubNames()).ToList();
        var experiments = (configuration.GetSection("experiments").Get<List<Experiment>>() ?? []).ToDictionary(x => x.Name, x => x.Variant);

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId || globalTableProviders.Contains(o.ItemName) || hubNames.Contains(o.ItemName) || o.EnergyModifier > 0))
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.InventoryItems)
            .Include(x => x.Masteries)
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.PreyGroups)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null) throw new Exception("Player not found");

        var world = player.GetWorld();

        var worldObj = world.GetBuildingByClientId(request.ObjectId);

        if (worldObj.GetClassName() != BuildingClassType.GreenHouse) throw new Exception($"Can't update green house for {worldObj.GetClassName()}");

        var gameItem = GameSettingsManager.Instance.GetItem(worldObj.ItemName) ?? throw new Exception($"Can't find game item for {worldObj.GetItemName()}");

        if (gameItem.NumCrop is null) throw new Exception("Num crop not found");

        var plotObj = worldObj.GetGreenHousePlot();

        if (!plotObj.CanHarvest()) throw new Exception("Green house is not ready to harvest");
        if (plotObj.ContractName is null) throw new Exception("Invalid contract name");
        
        var plotItem = GameSettingsManager.Instance.GetItem(plotObj.ContractName) ?? throw new Exception($"Can't find game item for {worldObj.ContractName}");

        worldObj.HarvestGreenHouse();

        for (var i = 0; i < gameItem.NumCrop; i++)
        {
            player.CollectDoobersRewards(plotObj.ContractName, coinMultiplier: 1);
        }

        if (gameItem.GetGameEventMechanic("greenHouseHarvest")?.RollOwner == true)
        {
            player.CollectDoobersRewards(gameItem.Name);
        }
        
        player.RollPreySpawns(world, gameItem, experiments);

        if (plotItem.HasMasteries())
            player.IncrementMastery(plotItem.Name, gameItem.NumCrop.Value);

        player.HandleQuestsProgress("harvestPlotsInGreenHouse", itemName: plotItem.Name, amount: gameItem.NumCrop.Value);
        player.TrackPlotHarvestInWeather(gameItem.NumCrop.Value);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class GreenHouseHarvestRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
}