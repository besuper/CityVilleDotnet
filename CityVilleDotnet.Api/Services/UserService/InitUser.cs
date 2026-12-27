using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Api.Pages;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Api.Services.UserService;

internal sealed class InitUser(CityVilleDbContext context, IConfiguration configuration) : AmfService
{
    public override async Task<ASObject> HandlePacket(object[] @params, Guid playerId, CancellationToken cancellationToken)
    {
        // Always start at the main world when loading the game
        // Also avoid an issue with bitmap size between worlds (GameWorld.as:2840)
        await context.Set<Player>()
            .Where(x => x.Id == playerId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastPlayedWorldType, WorldType.Main), cancellationToken);

        var hubNames = GameSettingsManager.Instance.GetPreyGroups().SelectMany(x => x.GetHubNames()).ToList();
        var mechanicPackItemNames = GameSettingsManager.Instance.GetMechanicPackItemNames();
        var experiments = (configuration.GetSection("experiments").Get<List<Experiment>>() ?? []).ToDictionary(x => x.Name, x => x.Variant);

        var playerObjects = context.Set<World>().Where(w => w.Player!.Id == playerId).SelectMany(w => w.Objects);
        var ownedItemNames = await playerObjects.Select(o => o.ItemName)
            .Union(playerObjects.Where(o => o.TargetBuildingName != null).Select(o => o.TargetBuildingName!))
            .ToListAsync(cancellationToken);

        var trackedUser = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Quests)
            .Include(x => x.InventoryItems)
            .Include(x => x.Flags)
            .Include(x => x.Coupons)
            .Include(x => x.HelperClicks.Where(c => !c.IsSent))
            .Include(x => x.PreyGroups)
            .ThenInclude(x => x.Hunters)
            .Include(x => x.Worlds)
            .ThenInclude(x => x.Objects.Where(o => o.TempId != -1 || o.EnergyModifier > 0 || hubNames.Contains(o.ItemName) || mechanicPackItemNames.Contains(o.ItemName)))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var trackedWorld = trackedUser.GetWorld();

        trackedUser.RefreshPreyGroups(trackedWorld, ServerUtils.GetCurrentTimeSeconds());

        // Remove the first building if user refresh before completing the tutorial to avoid being stuck
        if (trackedUser.IsNew && trackedWorld.Objects.FirstOrDefault(y => y.TempId != -1) is { } firstBuilding)
        {
            trackedWorld.RemoveBuilding(firstBuilding);
            context.Remove(firstBuilding);
        }

        trackedUser.UpdateEnergy();
        trackedUser.MarkHelperClicksSent();
        
        // Reset temp ids for every worlds
        foreach (var world in trackedUser.Worlds)
        {
            world.CleanTempIDs();
        }

        trackedUser.SpawnEligibleQuests(experiments, ownedItemNames);
        trackedUser.StartMissingSpawnedQuests();
        trackedUser.InitializeQuestStartValues();
        trackedUser.GrantEligibleItems(experiments, ownedItemNames);

        foreach (var obj in trackedUser.Worlds.SelectMany(x => x.Objects))
        {
            trackedUser.RefreshMechanicPack(obj);
        }

        await context.SaveChangesAsync(cancellationToken);

        // max timeTillReset is 72h
        var recentPostsSince = ServerUtils.TimeProvider.GetUtcNow().UtcDateTime.AddHours(-72);
        var viralAckSince = ServerUtils.TimeProvider.GetUtcNow().UtcDateTime.Add(-Player.ViralAckLifetime);

        var user = await context.Set<Player>()
            .AsSplitQuery()
            .AsNoTracking()
            .Include(x => x.Quests.OrderBy(q => q.Order))
            .Include(x => x.InventoryItems)
            .ThenInclude(x => x.StoredObject)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MapRects)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.IncentivizedExpansions)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MacroObjects)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.TrainOrder)
            .ThenInclude(x => x!.Workers)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.CrewMembers)
            .ThenInclude(x => x.Player)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.CustomerSources)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.StorageItems)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Slots)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.SupplyResources)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Workers)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.FranchiseLocation)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Travelers)
            .Include(x => x.SeenFlags)
            .Include(x => x.EarlyUnlocks)
            .Include(x => x.Timestamps)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.PartyPeeps)
            .Include(x => x.Flags)
            .Include(x => x.Coupons)
            .Include(x => x.HelperClicks)
            .Include(x => x.Wishlist)
            .Include(x => x.Friends.Where(f => f.Status == FriendshipStatus.Accepted))
            .ThenInclude(x => x.FriendPlayer)
            .ThenInclude(x => x!.Worlds.Where(w => w.Type == WorldType.Main))
            .ThenInclude(w => w.Objects.Where(o => o.HasHeart))
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Licenses)
            .Include(x => x.SubLicenses)
            .Include(x => x.Cars)
            .Include(x => x.CraftingParts)
            .Include(x => x.Tickets)
            .Include(x => x.RequestInventoryItems)
            .Include(x => x.Franchises)
            .ThenInclude(x => x.Locations)
            .Include(x => x.LotOrders) // FIXME: Limit orders
            .Include(x => x.VisitorHelpOrders) // FIXME: Limit orders
            .Include(x => x.HotelGuests)
            .Include(x => x.Masteries)
            .Include(x => x.SocialPosts.Where(p => p.CreatedAt > recentPostsSince || (p.TargetObjectId != null && p.Helpers.Any(h => !h.AckSeen && h.HelpedAt > viralAckSince))))
            .ThenInclude(x => x.TargetPlayer)
            .Include(x => x.SocialPosts.Where(p => p.CreatedAt > recentPostsSince || (p.TargetObjectId != null && p.Helpers.Any(h => !h.AckSeen && h.HelpedAt > viralAckSince))))
            .ThenInclude(x => x.Helpers)
            .ThenInclude(x => x.Helper)
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.PreyGroups)
            .ThenInclude(x => x.Captures)
            .Include(x => x.PreyGroups)
            .ThenInclude(x => x.Hunters)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (user is null)
            throw new Exception("Player not initialized correctly");

        var otherWorlds = await context.Set<World>()
            .AsNoTracking()
            .AsSplitQuery()
            .Include(w => w.Objects)
            .ThenInclude(o => o.Travelers)
            .Include(w => w.IncentivizedExpansions)
            .Where(w => w.Player!.Id == user.Id && w.Type != user.LastPlayedWorldType)
            .ToListAsync(cancellationToken);

        var userObj = AmfConverter.Convert(user.ToDto(otherWorlds));

        var quests = new ASObject();

        if (!user.IsNew)
        {
            var questComponent = user.ToQuestComponent();

            // avoid grantItemOnInit crash (#1009)
            foreach (var quest in questComponent)
            {
                quest.IsNew = false;
            }

            quests["QuestComponent"] = AmfConverter.Convert(questComponent);
        }

        if (userObj is null) throw new DomainException(GameErrorType.ForceReload, "Error while initializing user");

        return new CityVilleResponse().Data(userObj).MetaData(quests);
    }
}