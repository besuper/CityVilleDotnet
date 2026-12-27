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

public class ContractHarvest(CityVilleDbContext context) : AmfService<ContractHarvestRequest>
{
    public override async Task<ASObject> HandlePacket(ContractHarvestRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var globalTableProviders = GameSettingsManager.Instance.GetGlobalTableProviders();
        var wonderTerminals = GameSettingsManager.Instance.GetItemsByKeyword("wonderTerminal").Select(x => x.Name).ToList();

        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId || globalTableProviders.Contains(o.ItemName) || wonderTerminals.Contains(o.ItemName) || o.EnergyModifier > 0))
            .ThenInclude(o => o.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Travelers)
            .Include(x => x.InventoryItems)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .Include(x => x.GlobalTableOverrides)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.Masteries)
            .Include(x => x.Coupons)
            .Include(x => x.VisitorHelpOrders.Where(o => o.SenderId == request.Params.VisitorId))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();
        var obj = world.GetBuildingByClientId(request.ObjectId);

        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        var mechanic = gameItem.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("contractHarvest")
                       ?? throw new Exception($"No contractHarvest mechanic found for {obj.ItemName} in game mode {request.GameMode}");

        if (mechanic.ClassName?.StartsWith("VisitReplay") == true)
        {
            // There are no redeemVisitorHelpAction for mechanic buildings
            var visitorId = request.Params.VisitorId ?? throw new Exception("Missing visitor id");
            var emptyOrder = player.RedeemVisitorHelpTarget(visitorId, obj.WorldFlatId);

            if (emptyOrder is not null)
            {
                context.Set<VisitorHelpOrder>().Remove(emptyOrder);
            }
        }
        else if (gameItem.EnergyCost?.Harvest is not null)
        {
            player.RemoveEnergy(int.Parse(gameItem.EnergyCost.Harvest));
        }

        var contractName = mechanic.ClassName switch
        {
            "HarvestInvestmentMechanic" => player.HarvestInvestment(obj, gameItem),
            "HarvestContractMechanic" or "HarvestPeepContractMechanic" or "HarvestFriendContractMechanic"
                or "VisitReplayHarvestContractMechanic" or "VisitReplayHarvestPeepContractMechanic" or "VisitReplayHarvestFriendContractMechanic" => player.HarvestMechanicContract(obj, gameItem, mechanic),
            "HarvestWonderPeepContractMechanic" => player.HarvestWonderPeepContract(world, obj, gameItem, mechanic),
            _ => throw new Exception($"Contract harvest {mechanic.ClassName} is not supported")
        };

        player.HandleQuestsProgress("harvestContractByName", itemName: contractName);
        player.HandleQuestsProgress("harvestMechanicContractByKeywords", itemName: contractName);
        player.HandleQuestsProgress("harvestMechanicByKeywords", itemName: obj.GetItemName());

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class ContractHarvestRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(2)] public string GameMode { get; set; } = string.Empty;
    [AmfParam(3)] public ContractHarvestParamsRequest Params { get; set; } = new();
}

public class ContractHarvestParamsRequest
{
    [AmfParam("visitorId")] public string? VisitorId { get; set; }
}

public class ContractHarvestRequestValidator : AbstractValidator<ContractHarvestRequest>
{
    public ContractHarvestRequestValidator()
    {
        RuleFor(x => x.GameMode).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Params.VisitorId).MaximumLength(16);
    }
}