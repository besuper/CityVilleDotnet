using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

public sealed class Place(CityVilleDbContext context, ILogger<Place> logger) : AmfService<PlaceRequest>
{
    public override async Task<ASObject> HandlePacket(PlaceRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        logger.LogDebug("Received place action {@PlaceRequest}", request);

        // TODO: Implement components
        // ignore components for now

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.FranchiseLocation)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MapRects)
            .Include(x => x.InventoryItems)
            .Include(x => x.SeenFlags)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Masteries)
            .Include(x => x.GlobalTableOverrides)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Can't find user with UserId");

        var mapOwner = request.Params.FirstOrDefault()?.MapOwner;

        if (mapOwner is not null && mapOwner != player.Snuid)
        {
            logger.LogWarning("Place of {ItemName} rejected, map owner {MapOwner} is not the player {Snuid}", request.Building.ItemName, mapOwner, player.Snuid);
            return new CityVilleResponse().Error(GameErrorType.ForceReload);
        }

        var world = player.GetWorld();

        var gameItem = GameSettingsManager.Instance.GetItem(request.Building.ItemName);

        if (gameItem is null)
            throw new Exception("Can't build building not registered in XML file");

        var objId = world.GetAvailableBuildingId();

        var obj = new WorldObject(
            request.Building.ItemName,
            request.Building.ClassName,
            null,
            request.Building.Deleted,
            request.Building.Id, // Use id from the client as a temp id to avoid desync
            request.Building.State,
            request.Building.Direction,
            request.Building.BuildTime,
            ServerUtils.GetCurrentTime(),
            request.Building.Position.X,
            request.Building.Position.Y,
            request.Building.Position.Z,
            objId
        );

        if (gameItem.Construction is not null)
        {
            var constructionItem = GameSettingsManager.Instance.GetItem(gameItem.Construction);

            if (constructionItem?.NumberOfStages is null)
                throw new Exception($"Construction item not found with {gameItem.Construction}");

            obj.SetAsConstructionSite(gameItem.Construction, constructionItem.NumberOfStages.Value);
            player.AddObjectTableOverrides(objId, gameItem.GetGateOverrideTables("build"));
        }
        else
        {
            obj.InitHarvestEndTime();
        }

        world.AddBuilding(obj);

        world.GrantFreeExpansions(gameItem.GrantedExpansionsOnPlace, gameItem.GrantedExpansionType);

        if (player.HasItem(request.Building.ItemName))
        {
            var removedItem = player.RemoveItem(request.Building.ItemName);

            if (removedItem is not null)
                context.Set<InventoryItem>().Remove(removedItem);
        }
        else
        {
            if (gameItem.CostSetting is not null)
            {
                var ownedCount = 0;

                if (gameItem.CostSetting.ScalesWithItemCount)
                {
                    ownedCount = await context.Set<World>()
                        .Where(w => w.Player!.Id == playerId)
                        .SelectMany(w => w.Objects)
                        .CountAsync(o => o.StoredInId == null && o.ItemName == gameItem.Name, cancellationToken);
                }

                player.RemoveCoins(gameItem.CostSetting.GetCost(ownedCount));
            }
        }

        // TODO: Check coins, goods, energy, etc...
        // Add population

        player.HandleQuestsProgress("placeByClass", className: request.Building.ClassName.ToString());
        player.HandleQuestsProgress("placeBuildingByName", itemName: request.Building.ItemName);
        player.HandleQuestsProgress("placeByKeyword", itemName: request.Building.ItemName);

        if (obj.GetGameItem()?.MechanicPacks is not null)
        {
            await context.Entry(player).Collection(x => x.Quests).Query().LoadAsync(cancellationToken);
            await context.Entry(player).Collection(x => x.Flags).LoadAsync(cancellationToken);
            await context.Entry(player).Collection(x => x.Coupons).LoadAsync(cancellationToken);

            player.ReassociateSkyscraperCoupon(world, obj);
            player.RefreshMechanicPack(obj);
        }

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse().Data(new ASObject
        {
            { "id", obj.WorldFlatId }
        });
    }
}

public class PlaceRequest
{
    [AmfParam(1)] public BuildingPlaceRequest Building { get; set; } = new();
    [AmfParam(3)] public PlaceParamsRequest[] Params { get; set; } = [];
}

public class PlaceParamsRequest
{
    [AmfParam("mapOwner")] public int? MapOwner { get; set; }
}

public class BuildingPlaceRequest
{
    [AmfParam("position")] public PerformActionPositionRequest Position { get; set; } = new();
    [AmfParam("className")] public BuildingClassType ClassName { get; set; }
    [AmfParam("state")] public WorldObjectState State { get; set; }
    [AmfParam("itemName")] public string ItemName { get; set; } = string.Empty;
    [AmfParam("deleted")] public bool Deleted { get; set; }
    [AmfParam("direction")] public int Direction { get; set; }
    [AmfParam("id")] public int Id { get; set; }
    [AmfParam("buildTime")] public double? BuildTime { get; set; }
}

public class PlaceValidator : AbstractValidator<PlaceRequest>
{
    public PlaceValidator()
    {
        RuleFor(x => x.Building.ItemName).NotEmpty().MaximumLength(64);
    }
}