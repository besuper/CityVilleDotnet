using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class BuyMechanicDataGate(CityVilleDbContext context) : AmfService<BuyMechanicDataGateRequest>
{
    public override async Task<ASObject> HandlePacket(BuyMechanicDataGateRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.TempId == request.Building.Id || o.WorldFlatId == request.Building.Id || o.ItemName == "deco_farmers_1"))
            .ThenInclude(x => x.MechanicCounters)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var world = player.GetWorld();
        var obj = world.GetBuildingByClientId(request.Building.Id);

        var itemName = request.Params[0];

        if (itemName != obj.ItemName && itemName != obj.TargetBuildingName)
        {
            throw new Exception($"Item {itemName} doesn't match {obj.ItemName}");
        }

        var gameItem = GameSettingsManager.Instance.GetItem(itemName) ?? throw new Exception($"Can't find game item for {itemName}");
        var gate = gameItem.GetGates().FirstOrDefault(x => x.Name == request.Params[1]) ?? throw new Exception($"Can't find gate {request.Params[1]} for {itemName}");

        if (gate.Data == "masterHarvestCount")
        {
            var stand = world.Objects.FirstOrDefault(x => x.ItemName == "deco_farmers_1") ?? throw new Exception("Can't find deco farmers");
            var totalAmount = gate.Keys.OfType<GateKey>().Sum(x => x.Amount);
            var currentAmount = Math.Min(stand.GetMechanicCounter("harvestCount"), totalAmount);

            if (gate.CashCost > 0 && totalAmount > 0 && currentAmount < totalAmount)
            {
                var progress = 1 - (double)(totalAmount - currentAmount) / totalAmount;
                
                player.RemoveCash(Math.Max((int)Math.Floor((1 - progress) * gate.CashCost), 1));
            }

            stand.SetMechanicCounter("harvestCount", totalAmount);
        }
        else if (gate.Data is "build" or "pre_upgrade")
        {
            player.BuyMechanicGate(obj, gate);
        }
        else
        {
            player.BuyInvestmentGate(obj, gate);
        }

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class BuyMechanicDataGateRequest
{
    [AmfParam(1)] public BuyMechanicDataGateBuildingRequest Building { get; set; } = new();
    [AmfParam(3)] public string[] Params { get; set; } = [];
}

public class BuyMechanicDataGateBuildingRequest
{
    [AmfParam("id")] public int Id { get; set; }
}

public class BuyMechanicDataGateRequestValidator : AbstractValidator<BuyMechanicDataGateRequest>
{
    public BuyMechanicDataGateRequestValidator()
    {
        RuleFor(x => x.Params).Must(x => x.Length == 2);
        RuleForEach(x => x.Params).NotEmpty().MaximumLength(64);
    }
}
