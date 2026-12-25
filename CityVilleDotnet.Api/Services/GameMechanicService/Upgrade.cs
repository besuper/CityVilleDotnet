using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

public class Upgrade(CityVilleDbContext context) : AmfService<UpgradeRequest>
{
    public override async Task<ASObject> HandlePacket(UpgradeRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.CrewMembers)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects)
            .ThenInclude(x => x.Slots)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.MacroObjects)
            .Include(x => x.InventoryItems)
            .Include(x => x.Collections)
            .ThenInclude(x => x.Items)
            .Include(x => x.Masteries)
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();
        var obj = world.GetBuildingByClientId(request.ObjectId);
        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");
        var mechanic = gameItem.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("upgrade");

        if (mechanic?.GateName is null || mechanic.UpgradeMacroItemName is null || gameItem.Upgrade?.Name is null)
        {
            throw new Exception($"No macro object upgrade found for {obj.ItemName} in game mode {request.GameMode}");
        }

        if (!player.HasGateKeys(obj, gameItem, mechanic.GateName))
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage($"Upgrade requirements of {obj.ItemName} are not met");
        }

        foreach (var consumed in player.ConsumeInventoryGate(gameItem, mechanic.GateName))
        {
            context.Set<InventoryItem>().Remove(consumed);
        }

        obj.UpgradeBuilding(gameItem.GetFirstDeriveItem(gameItem), gameItem.Upgrade.Name);
        world.UpgradeMacroObject(obj, mechanic.UpgradeMacroItemName);
        player.HandleQuestsProgress("upgradeItemByName", itemName: gameItem.Name);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class UpgradeRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(2)] public string GameMode { get; set; } = string.Empty;
    [AmfParam(3)] public UpgradeParamsRequest Params { get; set; } = new();
}

public class UpgradeParamsRequest
{
    [AmfParam("operation")] public string Operation { get; set; } = string.Empty;
}

public class UpgradeRequestValidator : AbstractValidator<UpgradeRequest>
{
    public UpgradeRequestValidator()
    {
        RuleFor(x => x.GameMode).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Params.Operation).Equal("onMacroObjectUpgrade");
    }
}
