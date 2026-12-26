using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Pages;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class Harvest(CityVilleDbContext context, ILogger<Harvest> logger, IConfiguration configuration) : AmfService<HarvestRequest>
{
    public override async Task<ASObject> HandlePacket(HarvestRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var globalTableProviders = GameSettingsManager.Instance.GetGlobalTableProviders();
        var countedItems = GameSettingsManager.Instance.GetFeatureDataCountedItems();
        var hubNames = GameSettingsManager.Instance.GetPreyGroups().SelectMany(x => x.GetHubNames()).ToList();
        var experiments = (configuration.GetSection("experiments").Get<List<Experiment>>() ?? []).ToDictionary(x => x.Name, x => x.Variant);

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o =>
                o.TempId == request.Building.Id || o.WorldFlatId == request.Building.Id || globalTableProviders.Contains(o.ItemName) || hubNames.Contains(o.ItemName) || o.ClassName == BuildingClassType.DockHouse ||
                o.ClassName == BuildingClassType.Pier || o.EnergyModifier > 0 || countedItems.Contains(o.ItemName)))
            .ThenInclude(x => x.FranchiseLocation)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o =>
                o.TempId == request.Building.Id || o.WorldFlatId == request.Building.Id || globalTableProviders.Contains(o.ItemName) || hubNames.Contains(o.ItemName) || o.ClassName == BuildingClassType.DockHouse ||
                o.ClassName == BuildingClassType.Pier || o.EnergyModifier > 0 || countedItems.Contains(o.ItemName)))
            .ThenInclude(x => x.Workers)
            .Include(x => x.InventoryItems)
            .Include(x => x.SeenFlags)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Masteries)
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.EarlyUnlocks)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.PreyGroups)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();
        var obj = world.GetBuildingByClientId(request.Building.Id);

        var itemName = obj.GetItemName() ?? throw new Exception($"Item name for {obj.WorldFlatId} is null, can't harvest");

        var gameItem = GameSettingsManager.Instance.GetItem(itemName) ?? throw new Exception($"Can't find game item for {itemName}");

        var harvestParams = request.Params.FirstOrDefault();
        var isFranchiseHarvest = obj.IsFranchiseSupplied() && harvestParams?.CommodityLeft > 0;

        if (!isFranchiseHarvest && !obj.CanHarvest())
        {
            throw new Exception($"Building {obj.WorldFlatId} is not harvestable (state {obj.State}, visits {obj.Visits}, plant time {obj.PlantTime})");
        }

        if (!isFranchiseHarvest && !obj.IsTaxiReady && gameItem.EnergyCost?.Harvest is not null)
        {
            player.RemoveEnergy(int.Parse(gameItem.EnergyCost.Harvest));
        }

        var contractName = obj.ContractName;

        int coinYield;
        int cashYield;
        List<int> secureRands;

        if (isFranchiseHarvest)
        {
            (coinYield, cashYield, secureRands) = player.HarvestFranchise(obj, harvestParams?.NpcCount ?? 0);
        }
        else
        {
            (coinYield, cashYield, secureRands) = player.HarvestObject(world, obj, ServerUtils.GetActionTime(request.ClientEnqueueTime));
        }

        player.TrackHarvest(world, obj, itemName, contractName, experiments);

        if (obj.ClassName == BuildingClassType.Plot)
        {
            player.TrackPlotHarvestInWeather();
        }

        logger.LogDebug("Secure rands {Join}", string.Join(",", secureRands.ToArray()));
        logger.LogDebug("Secure rands {SecureRandsCount}", secureRands.Count);

        var objectPopulation = gameItem.Population?.Min ?? -1;
        var worldPopulation = world.GetCurrentPopulation();

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse().Data(new ASObject
        {
            ["retCoinYield"] = coinYield,
            ["retCashYield"] = cashYield,
            ["secureRands"] = AmfConverter.Convert(secureRands),
            ["objectPopulation"] = objectPopulation,
            ["worldPopulation"] = worldPopulation
        });
    }
}

public class HarvestRequest
{
    [AmfParam(1)] public BuildingHarvestRequest Building { get; set; } = new();
    [AmfParam(2)] public long? ClientEnqueueTime { get; set; }
    [AmfParam(3)] public HarvestParamsRequest[] Params { get; set; } = [];
}

public class HarvestParamsRequest
{
    [AmfParam("npcCount")] public int? NpcCount { get; set; }
    [AmfParam("commodityLeft")] public int? CommodityLeft { get; set; }
}

public class BuildingHarvestRequest
{
    [AmfParam("id")] public int Id { get; set; }
}