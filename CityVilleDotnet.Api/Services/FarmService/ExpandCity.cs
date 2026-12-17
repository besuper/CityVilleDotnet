using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using FluentValidation;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.FarmService;

public class ExpandCity(CityVilleDbContext context, ILogger<ExpandCity> logger) : AmfService<ExpandCityRequest>
{
    private const string PermitName = "permits";
    private const string FreeExpansionName = "free_expansions";
    private const string SpecialExpansionName = "expand_12_12_special";
    private const string CruiseExpansionName = "expand_12_12_cruise";

    public override async Task<ASObject> HandlePacket(ExpandCityRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var item = GameSettingsManager.Instance.GetItem(request.ItemName);

        if (item is null) throw new Exception($"Can't find item {request.ItemName}");
        if (item.Height is null || item.Width is null) throw new Exception($"Item {request.ItemName} has no height or width defined");

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MapRects)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.IncentivizedExpansions)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.CrewMembers)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Slots)
            .Include(x => x.InventoryItems)
            .Include(x => x.Licenses)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Can't find player");

        var isLightExpansion = request.ItemName == Player.LightExpansionName;

        if (isLightExpansion && !player.HasPassedLightLevelGate())
        {
            throw new DomainException(GameErrorType.ForceReload, "Light level too low to expand this city");
        }

        var tier = player.GetExpansionTier();
        var isFree = player.CountInventoryItem(FreeExpansionName) > 0;
        
        // GMExpand::onConfirmationDialogClose, pier and cruise expansions don't use permits
        var isSpecialExpansion = request.ItemName is SpecialExpansionName or CruiseExpansionName;
        
        var requiredPermit = isFree || isSpecialExpansion ? 0 : player.GetRequiredExpansionPermits(tier);

        if (player.CountInventoryItem(PermitName) < requiredPermit)
            throw new DomainException(GameErrorType.ForceReload, $"You need {requiredPermit} {PermitName} to expand this city");

        if (item.Cost is not null && !isFree)
            player.RemoveCoins(item.Cost.Value);

        var world = player.GetWorld();

        if (world.MapRects.Any(m => m.X == request.Coordinates.X && m.Y == request.Coordinates.Y))
        {
            logger.LogError("Map expansion already exist {PlayerSnuid} {MapRectsCount} | {CoordinatesX} {CoordinatesY}", player.Snuid, world.MapRects.Count, request.Coordinates.X, request.Coordinates.Y);
            return new CityVilleResponse(); // TODO: not really good
        }

        var newMapRect = new MapRect
        {
            X = request.Coordinates.X,
            Y = request.Coordinates.Y,
            Height = item.Height.Value,
            Width = item.Width.Value
        };

        world.AddMapRect(newMapRect);

        var remappedIds = new List<object>();

        foreach (var tree in request.Trees)
        {
            var newTree = new WorldObject(
                tree.ItemName,
                BuildingClassType.Wilderness,
                null,
                false,
                tree.Id,
                WorldObjectState.Static,
                0,
                ServerUtils.GetCurrentTime(),
                ServerUtils.GetCurrentTime(),
                tree.X,
                tree.Y,
                0,
                world.GetAvailableBuildingId()
            );

            world.AddBuilding(newTree);

            remappedIds.Add(new
            {
                id = tree.Id,
                newId = newTree.WorldFlatId
            });
        }

        var finalIds = new List<int>();
        var incentivizedExpansion = world.IncentivizedExpansions.FirstOrDefault(e => e.IsActive() && e.X == request.Coordinates.X && e.Y == request.Coordinates.Y);

        if (incentivizedExpansion is not null)
        {
            var config = GameSettingsManager.Instance.GetDynamicExpansion(incentivizedExpansion.ExpansionId);

            if (config is not null)
            {
                var rewards = config.GetRewards().Where(r => r.Callback == "embedRewardInWorld" && !r.IsInventoryOnly());
                var tempIds = request.TempIds ?? [];

                foreach (var (reward, tempId) in rewards.Zip(tempIds))
                {
                    var rewardObj = world.EmbedDynamicExpansionObject(reward, incentivizedExpansion.X!.Value, incentivizedExpansion.Y!.Value, tempId);

                    finalIds.Add(rewardObj.WorldFlatId);
                }
            }

            incentivizedExpansion.Complete();
        }

        world.SetLastExpansionTier(tier);

        if (isLightExpansion)
        {
            var license = player.PurchaseLightExpansion();

            if (license is not null)
            {
                context.Set<LicenseItem>().Remove(license);
            }
        }
        else
        {
            var otherWorldsPopulation = await context.Set<World>()
                .Where(w => w.Player!.Id == playerId && w.Type != world.Type)
                .SumAsync(w => w.Population, cancellationToken);

            player.UpdatePopulationOnExpansion(otherWorldsPopulation);
            player.IncrementExpansionsPurchased();
        }

        if (isFree)
        {
            var removedItem = player.RemoveItem(FreeExpansionName, 1);

            if (removedItem is not null)
            {
                context.Set<InventoryItem>().Remove(removedItem);
            }
        }
        else if (requiredPermit > 0)
        {
            var removedItem = player.RemoveItem(PermitName, requiredPermit);

            if (removedItem is not null)
            {
                context.Set<InventoryItem>().Remove(removedItem);
            }
        }

        player.HandleQuestsProgress("incrementalExpansionCount");
        player.HandleQuestsProgress("expand");

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse().Data(new ASObject
        {
            { "trees", remappedIds },
            { "finalIds", finalIds },
        });
    }
}

public sealed class ExpandCityRequest
{
    [AmfParam(0)] public string ItemName { get; set; } = string.Empty;
    [AmfParam(1)] public ExpandCityCoordinates Coordinates { get; set; } = new();
    [AmfParam(2)] public ExpandCityTree[] Trees { get; set; } = [];
    [AmfParam(3)] public int[]? TempIds { get; set; }
}

public class ExpandCityCoordinates
{
    [AmfParam("x")] public int X { get; set; }
    [AmfParam("y")] public int Y { get; set; }
}

public class ExpandCityTree
{
    [AmfParam("id")] public int Id { get; set; }
    [AmfParam("itemName")] public string ItemName { get; set; } = string.Empty;
    [AmfParam("x")] public int X { get; set; }
    [AmfParam("y")] public int Y { get; set; }
}

public class ExpandCityRequestValidator : AbstractValidator<ExpandCityRequest>
{
    public ExpandCityRequestValidator()
    {
        RuleFor(x => x.ItemName).NotEmpty().MaximumLength(64);
        RuleForEach(x => x.Trees).ChildRules(tree => { tree.RuleFor(x => x.ItemName).NotEmpty().MaximumLength(64); });
    }
}