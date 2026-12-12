using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.UserService;

public class MakeResourceInstantReady(CityVilleDbContext context, ILogger<MakeResourceInstantReady> logger) : AmfService<MakeResourceInstantReadyRequest>
{
    public override async Task<ASObject> HandlePacket(MakeResourceInstantReadyRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.BuildingId || o.TempId == request.BuildingId || o.ItemName.StartsWith("macro_terminal_cargo_")))
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null) throw new Exception("Player not found");

        var world = player.GetWorld();
        var obj = world.GetBuildingByClientId(request.BuildingId);

        if (obj is null) throw new Exception("Building not found");

        // A business is only made ready by hailing a taxi
        if (obj.GetClassName().IsBusiness())
        {
            var taxiDispatches = await context.Set<Player>()
                .Where(x => x.Id == playerId)
                .SelectMany(x => x.Worlds)
                .SelectMany(x => x.Objects)
                .Where(x => x.ClassName == BuildingClassType.TaxiDispatch)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            if (!obj.MakeReadyByTaxi() || !player.UseTaxiInstaHarvest(taxiDispatches))
            {
                return new CityVilleResponse().Error(GameErrorType.InvalidState);
            }

            player.HandleQuestsProgress("instantReadyByClass", className: obj.ClassName.ToString());

            await context.SaveChangesAsync(cancellationToken);
            return GatewayService.CreateEmptyResponse();
        }

        if (obj.State != WorldObjectState.Planted || !obj.AllowsInstantReady())
            return new CityVilleResponse().Error(GameErrorType.InvalidState);

        var cost = obj.GetCostToMakeReady(world.GetAirplaneGrowTimeDiscount());

        logger.LogDebug("Bought instant finish for {BuildingClassType} cost {Cost}", obj.ClassName, cost);

        player.RemoveCash(cost);
        obj.MakeInstantReady();

        player.HandleQuestsProgress("instantReadyByClass", className: obj.ClassName.ToString());

        await context.SaveChangesAsync(cancellationToken);
        return GatewayService.CreateEmptyResponse();
    }
}

public class MakeResourceInstantReadyRequest
{
    [AmfParam(0)] public int BuildingId { get; set; }
}