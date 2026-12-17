using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

public sealed class Finish(CityVilleDbContext context) : AmfService<FinishRequest>
{
    public override async Task<ASObject> HandlePacket(FinishRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.FranchiseLocation)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.StorageItems)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Slots)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.CrewMembers)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MapRects)
            .Include(x => x.InventoryItems)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.Coupons)
            .Include(x => x.Flags.Where(f => f.Name == "completed_bridge" || f.Name == "show_energy_modifier" || f.Name.StartsWith("flag_")))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();

        var obj = world.GetBuildingByClientId(request.Building.Id);

        if (obj.Builds is null)
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage($"No builds element in object {obj.WorldFlatId} {obj.ItemName} {obj.TargetBuildingName}");
        }

        if (!obj.IsConstructionComplete())
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage($"Construction is not complete! {obj.WorldFlatId} {obj.ItemName} {obj.TargetBuildingName}");
        }

        var constructionItemName = obj.ItemName;

        var createdObjects = obj.FinishConstruction();

        foreach (var newObject in createdObjects)
        {
            newObject.UpdateWorldFlatId(world.GetAvailableBuildingId());
            world.AddBuilding(newObject);
        }

        var finishedItem = GameSettingsManager.Instance.GetItem(obj.GetItemName());

        if (finishedItem is not null)
        {
            world.GrantFreeExpansions(finishedItem.GrantedExpansionsOnFinish, finishedItem.GrantedExpansionType);

            foreach (var consumed in player.ConsumeInventoryGate(finishedItem, "build"))
            {
                context.Set<InventoryItem>().Remove(consumed);
            }

            var usedCrewBonus = player.UseCrewBonus(obj, finishedItem, "build");

            if (usedCrewBonus is not null)
            {
                context.Set<InventoryItem>().Remove(usedCrewBonus);
            }

            player.UseAddToWorldHarvestLoopCoupon(finishedItem);
        }

        player.RemoveObjectTableOverrides(obj.WorldFlatId);

        if (obj.GetClassName() == BuildingClassType.ZooEnclosure)
        {
            obj.GrantInitialZooAnimal(player.Snuid);
        }

        if (obj.GetClassName() == BuildingClassType.Bridge)
        {
            player.CompleteBridge();
        }

        if (obj.GetClassName() == BuildingClassType.PowerStation)
        {
            player.ActivateEnergyModifierBar();
        }

        if (finishedItem?.MechanicPacks is not null)
        {
            await context.Entry(player).Collection(x => x.Quests).Query().LoadAsync(cancellationToken);
            await context.Entry(player).Collection(x => x.Flags).Query().LoadAsync(cancellationToken);

            player.RefreshMechanicPack(obj);
        }

        world.CalculatePopulation();

        player.HandleQuestsProgress(""); // Empty actionType to force recheck counts
        player.HandleQuestsProgress("finishConstructionByName", itemName: obj.GetItemName());
        player.HandleQuestsProgress("finishConstructionByKeyword", itemName: obj.GetItemName());
        player.HandleQuestsProgress("finishConstructionByClass", className: obj.GetClassName().ToString());

        player.CollectDoobersRewards(constructionItemName);

        if (obj.GetClassName() == BuildingClassType.Corporation && finishedItem is not null)
        {
            player.OnAddCorporation(finishedItem);
        }

        if (finishedItem?.GetGameEventMechanic("finish")?.ClassName == "CityAtNightMechanic")
        {
            player.OpenCityAtNight(finishedItem.Name);
        }

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse().Data(new ASObject
        {
            ["id"] = obj.WorldFlatId
        });
    }
}

public class FinishRequest
{
    [AmfParam(1)] public BuildingFinishRequest Building { get; set; } = new();
}

public class BuildingFinishRequest
{
    [AmfParam("id")] public int Id { get; set; }
}