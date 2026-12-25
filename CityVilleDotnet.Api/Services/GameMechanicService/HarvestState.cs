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

public sealed class HarvestState(CityVilleDbContext context, IConfiguration configuration) : AmfService<HarvestStateRequest>
{
    public override async Task<ASObject> HandlePacket(HarvestStateRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var globalTableProviders = GameSettingsManager.Instance.GetGlobalTableProviders();
        var hubNames = GameSettingsManager.Instance.GetPreyGroups().SelectMany(x => x.GetHubNames()).ToList();
        var experiments = (configuration.GetSection("experiments").Get<List<Experiment>>() ?? []).ToDictionary(x => x.Name, x => x.Variant);

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId || globalTableProviders.Contains(o.ItemName) || hubNames.Contains(o.ItemName) || o.StoredInId != null || o.EnergyModifier > 0))
            .ThenInclude(x => x.Slots)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId || globalTableProviders.Contains(o.ItemName) || hubNames.Contains(o.ItemName) || o.StoredInId != null || o.EnergyModifier > 0))
            .ThenInclude(x => x.SupplyResources)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId || globalTableProviders.Contains(o.ItemName) || hubNames.Contains(o.ItemName) || o.StoredInId != null || o.EnergyModifier > 0))
            .ThenInclude(x => x.CustomerSources)
            .Include(x => x.InventoryItems)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.PreyGroups)
            .Include(x => x.Flags)
            .Include(x => x.HotelGuests.Where(g => g.HotelId == request.ObjectId))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null) throw new Exception("Player not found");

        var world = player.GetWorld();

        var obj = world.GetBuildingByClientId(request.ObjectId);

        if (request.Action?.Operation == "process")
        {
            obj.AddBusStopCustomer();

            await context.SaveChangesAsync(cancellationToken);

            return GatewayService.CreateEmptyResponse();
        }

        var gameItem = obj.GetGameItem() ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        if (gameItem.CanYieldPopulationItems())
        {
            await context.Entry(world).Collection(x => x.Objects)
                .Query()
                .Where(x => x.ClassName == BuildingClassType.Residence)
                .Include(x => x.MechanicCounters)
                .LoadAsync(cancellationToken);
        }

        if (obj.HasStoredObjectsHarvest())
        {
            player.RemoveEnergy(obj.GetStoredObjectsHarvestEnergyCost(gameItem, world.Objects));
        }
        else if (gameItem.IsStorageSupply())
        {
            player.RemoveEnergy(obj.GetStorageSupplyHarvestEnergyCost(gameItem));
        }
        else if (gameItem.IsThemeParkSupply())
        {
            // ThemeParkHarvestMechanic::getRequiredEnergy
            player.RemoveEnergy(obj.SupplyResources.Count);
        }
        else if (gameItem.EnergyCost?.Harvest is not null)
        {
            player.RemoveEnergy(int.Parse(gameItem.EnergyCost.Harvest));
        }

        if (obj.IsBusStop())
        {
            player.PayBusStopHarvest(obj, gameItem);
        }

        var coinMultiplier = obj.GetHarvestStateCoinMultiplier(gameItem) * player.GetGuestsHarvestMultiplier(world.Type, obj, gameItem);

        var supplyResourceNames = obj.GetSupplyResourceNames();

        obj.Harvest();

        if (obj.HasHotelGuests())
        {
            player.CheckOutHotel(world.Type, obj);
        }

        if (obj.HasStoredObjectsHarvest())
        {
            world.ReplantStoredObjects(obj);
        }

        var harvestedStoredObjects = obj.GetHarvestedStoredObjects(world.Objects);

        if (obj.HasStoredObjectsHarvest())
        {
            player.CollectStoredObjectsRewards(gameItem, harvestedStoredObjects);
        }
        else if (gameItem.IsStorageSupply())
        {
            player.CollectStorageSupplyRewards(gameItem, supplyResourceNames);
        }
        else if (gameItem.GetGameEventMechanic("harvestState") is { ClassName: "ZPCHarvestMechanic" } cappedHarvest)
        {
            player.CollectCappedHarvestRewards(gameItem, cappedHarvest, coinMultiplier);
        }
        else
        {
            player.CollectDoobersRewards(obj.GetItemName(), coinMultiplier: coinMultiplier);
        }

        player.RollHarvestStatePreySpawns(world, obj, gameItem, experiments);

        player.HandleQuestsProgress("harvestByClass", className: obj.GetClassName().ToString(), storedObjects: harvestedStoredObjects);
        player.HandleQuestsProgress("harvestBusinessByName", itemName: obj.GetItemName(), storedObjects: harvestedStoredObjects);
        player.HandleQuestsProgress("harvestBusinessByClass", className: obj.GetClassName().ToString(), storedObjects: harvestedStoredObjects);
        player.HandleQuestsProgress("harvestMechanicByKeywords", itemName: obj.GetItemName(), storedObjects: harvestedStoredObjects);
        player.HandleQuestsProgress("harvestByKeyword", itemName: obj.GetItemName(), storedObjects: harvestedStoredObjects);
        player.HandleQuestsProgress("harvestBusinessByKeyword", itemName: obj.GetItemName(), storedObjects: harvestedStoredObjects);
        player.HandleQuestsProgress("harvestItemByName", itemName: obj.GetItemName(), storedObjects: harvestedStoredObjects);
        player.HandleQuestsProgress("harvestResidenceByName", itemName: obj.GetItemName(), storedObjects: harvestedStoredObjects);
        player.HandleQuestsProgress("harvestResidenceByRegEx", itemName: obj.GetItemName(), storedObjects: harvestedStoredObjects);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class HarvestStateRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(3)] public HarvestStateAction? Action { get; set; }
}

public class HarvestStateAction
{
    [AmfParam("operation")] public string? Operation { get; set; }
}