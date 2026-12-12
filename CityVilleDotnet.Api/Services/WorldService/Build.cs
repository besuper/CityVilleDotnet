using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class Build(CityVilleDbContext context, ILogger<Build> logger) : AmfService<BuildRequest>
{
    public override async Task<ASObject> HandlePacket(BuildRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => (o.TempId == request.Building.Id || o.WorldFlatId == request.Building.Id) || o.EnergyModifier > 0))
            .ThenInclude(x => x.FranchiseLocation)
            .Include(x => x.InventoryItems)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.Building.Id);
        
        if (obj.Builds is null)
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage($"No builds element in object {obj.WorldFlatId} {obj.ItemName} {obj.TargetBuildingName}");
        }
        
        if (obj.IsConstructionComplete())
        {
            logger.LogError($"Construction is already complete! {obj.WorldFlatId} {obj.ItemName} {obj.TargetBuildingName}");
            
            // ignore this issue, some broken old worlds can have weird issues with build transaction
            return new CityVilleResponse();
        }

        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        if (gameItem.NumberOfStages is null)
        {
            throw new Exception($"Game item {obj.ItemName} doesn't have number of stages defined");
        }

        if (gameItem.EnergyCost?.Build is not null)
        {
            player.RemoveEnergy(int.Parse(gameItem.EnergyCost.Build));
        }
        else if (gameItem.EnergyCostPerBuild is not null)
        {
            player.RemoveEnergy(gameItem.EnergyCostPerBuild.Value);
        }

        if (obj.CompletePreGate())
        {
            var targetItem = GameSettingsManager.Instance.GetItem(obj.TargetBuildingName!) ?? throw new Exception($"Can't find game item for {obj.TargetBuildingName}");

            foreach (var consumed in player.ConsumeInventoryGate(targetItem, "pre_build"))
            {
                context.Set<InventoryItem>().Remove(consumed);
            }
        }

        obj.AddConstructionStage();

        if (obj.Stage != gameItem.NumberOfStages)
        {
            player.CollectDoobersRewards(obj.TargetBuildingName!, construction: true);
        }

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse().Data(new ASObject
        {
            { "id", obj.WorldFlatId }
        });
    }
}

public class BuildRequest
{
    [AmfParam(1)] public BuildBuildingRequest Building { get; set; } = new();
}

public class BuildBuildingRequest
{
    [AmfParam("id")] public int Id { get; set; }
}