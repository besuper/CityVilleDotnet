using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

internal sealed class SupplyState(CityVilleDbContext context) : AmfService<SupplyStateRequest>
{
    public override async Task<ASObject> HandlePacket(SupplyStateRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId))
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken);

        if (player is null) throw new Exception("Player not found");

        var world = player.GetWorld();

        var obj = world.GetBuildingByClientId(request.ObjectId);

        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");
        var mechanic = gameItem.GetGameEventMechanic("supplyState") ?? throw new Exception($"No supplyState mechanic on {obj.ItemName}");

        if (gameItem.IsOpenSupplyState())
        {
            if (request.Params.Operation == "open")
            {
                obj.OpenFarmersMarket(gameItem.GetOpenDuration(), mechanic.Counter);
                
                player.HandleQuestsProgress("countFarmersMarketOpenings", itemName: obj.ItemName);
            }
            else if (request.Params.Operation == "reset")
            {
                obj.CloseFarmersMarket();
            }
            else
            {
                throw new Exception($"Unsupported supplyState operation {request.Params.Operation} on {obj.ItemName}");
            }
        }
        else
        {
            player.ProcessGoods(gameItem);
            obj.OpenBusiness(player.Level);
        }

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class SupplyStateRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(3)] public SupplyStateParamsRequest Params { get; set; } = new();
}

public class SupplyStateParamsRequest
{
    [AmfParam("operation")] public string Operation { get; set; } = string.Empty;
}

public class SupplyStateRequestValidator : AbstractValidator<SupplyStateRequest>
{
    public SupplyStateRequestValidator()
    {
        RuleFor(x => x.Params.Operation).MaximumLength(64);
    }
}
