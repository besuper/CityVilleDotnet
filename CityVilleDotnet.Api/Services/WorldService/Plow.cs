using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class Plow(CityVilleDbContext context) : AmfService<PlowRequest>
{
    public override async Task<ASObject> HandlePacket(PlowRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects.Where(o => o.TempId == request.Building.Id || o.WorldFlatId == request.Building.Id || o.EnergyModifier > 0))
            .ThenInclude(x => x.Workers)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.Building.Id);

        if ((obj.State == WorldObjectState.Planted || obj.State == WorldObjectState.Grown) && !obj.IsWithered())
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage($"Can't plow this plot! {obj.State} {obj.WorldFlatId} {obj.ItemName} {obj.ContractName}");
        }

        var settings = GameSettingsManager.Instance.GetSettings();

        if (settings.PlowCost > 0)
        {
            player.RemoveCoins(settings.PlowCost);
        }

        if (settings.PlowXp > 0)
        {
            player.AddXp(settings.PlowXp);
        }

        obj.Plow();

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class PlowRequest
{
    [AmfParam(1)] public BuildingPlowRequest Building { get; set; } = new();
}

public class BuildingPlowRequest
{
    [AmfParam("id")] public int Id { get; set; }
}