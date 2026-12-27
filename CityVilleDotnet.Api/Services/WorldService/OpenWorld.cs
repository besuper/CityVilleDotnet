using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Common.GameWorlds;
using CityVilleDotnet.Api.Pages;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

public class OpenWorld(CityVilleDbContext context, IConfiguration configuration, ILogger<OpenWorld> logger) : AmfService<OpenWorldRequest>
{
    public override async Task<ASObject> HandlePacket(OpenWorldRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        // Called after visiting friend, might be used to load player world back and move to different player worlds

        logger.LogDebug("OpenWorld for user {UserId} targeting {OwnerId} world {WorldType}", playerId, request.OwnerId, request.WorldType);

        var firstTimeLoaded = await GameWorldFactory.EnsureCreatedAsync(context, playerId, request.OwnerId, request.WorldType, cancellationToken);

        var playerToLoad = await context.Set<Player>()
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.CustomerSources)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.StorageItems)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.Slots)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.SupplyResources)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.Travelers)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.Workers)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.FranchiseLocation)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.Objects)
            .ThenInclude(o => o.CrewMembers)
            .ThenInclude(c => c.Player)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.MapRects)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.IncentivizedExpansions)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.MacroObjects)
            .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
            .ThenInclude(w => w.TrainOrder)
            .ThenInclude(o => o!.Workers)
            .Include(x => x.Cars)
            .Include(x => x.CraftingParts)
            .Include(x => x.Tickets)
            .Include(x => x.Coupons)
            .Include(x => x.HotelGuests)
            .Include(x => x.PartyPeeps)
            .Include(x => x.Flags)
            .FirstOrDefaultAsync(x => x.Snuid == request.OwnerId, cancellationToken);

        if (playerToLoad is null)
            throw new Exception($"Unable to find player with Player.Uid {request.OwnerId}");

        playerToLoad.SwitchWorld(request.WorldType);

        logger.LogInformation("OpenWorld sending world {WorldType} with population {Population}/{PopulationCap}",
            playerToLoad.GetWorld().Type, playerToLoad.GetWorld().Population, playerToLoad.GetWorld().PopulationCap);

        var otherWorlds = await context.Set<World>()
            .AsNoTracking()
            .AsSplitQuery()
            .Include(w => w.Objects)
            .Include(w => w.IncentivizedExpansions)
            .Where(w => w.Player!.Id == playerToLoad.Id && w.Type != request.WorldType)
            .ToListAsync(cancellationToken);

        var dtoUser = playerToLoad.ToDto(otherWorlds);

        var response = AmfConverter.Convert(dtoUser.UserInfo) as ASObject;

        // The client already shows its cached world (kept up to date by metadata.worldUpdate), sending it again reloads the whole map
        if (!request.PreloadRequired)
            response!.Remove("world");

        var featuredData = dtoUser.FeatureData;

        if (playerToLoad.IsSamantha())
        {
            // socialInventory feature is enabled after level 10
            // TODO: Check if needed to implement it better
            featuredData["socialInventory"] = new SocialInventoryFeatureDto
            {
                SamObjectIds = playerToLoad.GetWorld().Objects.ToDictionary(x => x.WorldFlatId.ToString(), _ => 0)
            };
        }

        if (playerToLoad.Id == playerId)
        {
            var trackedPlayer = await context.Set<Player>()
                .AsSplitQuery()
                .Include(x => x.Quests)
                .Include(x => x.InventoryItems)
                .Include(x => x.Flags)
                .Include(x => x.Coupons)
                .Include(x => x.Worlds.Where(w => w.Type == request.WorldType))
                .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

            if (trackedPlayer is null)
                throw new Exception("Unable to find player");

            trackedPlayer.SwitchWorld(request.WorldType);

            var experiments = (configuration.GetSection("experiments").Get<List<Experiment>>() ?? []).ToDictionary(x => x.Name, x => x.Variant);

            var playerObjects = context.Set<World>()
                .AsNoTracking()
                .Where(w => w.Player!.Id == playerId)
                .SelectMany(w => w.Objects);
            
            var ownedItemNames = await playerObjects.Select(o => o.ItemName)
                .Union(playerObjects.Where(o => o.TargetBuildingName != null).Select(o => o.TargetBuildingName!))
                .ToListAsync(cancellationToken);

            trackedPlayer.SpawnEligibleQuests(experiments, ownedItemNames);
            trackedPlayer.InitializeQuestStartValues();
            
            trackedPlayer.HandleQuestsProgress("travel", itemName: request.WorldType.ToDescriptionString());

            await context.SaveChangesAsync(cancellationToken);
        }
        else
        {
            var visitor = await context.Set<Player>().FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Unable to find player");

            visitor.VisitWorld(request.WorldType);

            await context.SaveChangesAsync(cancellationToken);
        }

        response!["franchises"] = new List<object>();
        response["citySim"] = AmfConverter.Convert(dtoUser.UserInfo.World!.CitySim);
        response["featureData"] = AmfConverter.Convert(featuredData);
        response["visitDeltas"] = new ASObject();
        response["firstTimeLoaded"] = firstTimeLoaded;
        response["crews"] = AmfConverter.Convert(dtoUser.Crews);
        response["ugc"] = AmfConverter.Convert(playerToLoad.ToUgcMapDto());
        response["orders"] = AmfConverter.Convert(playerToLoad.ToHotelOrdersDto(request.WorldType));

        return new CityVilleResponse().Data(response);
    }
}

public class OpenWorldRequest
{
    [AmfParam(0)] public int OwnerId { get; set; }
    [AmfParam(1)] public WorldType WorldType { get; set; }
    [AmfParam(3)] public bool PreloadRequired { get; set; }
}
