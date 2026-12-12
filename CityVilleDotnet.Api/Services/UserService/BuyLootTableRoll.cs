using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.UserService;

public class BuyLootTableRoll(CityVilleDbContext context) : AmfService<BuyLootTableRollRequest>
{
    public override async Task<ASObject> HandlePacket(BuyLootTableRollRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.InventoryItems)
            .Include(x => x.FeatureRollCounters)
            .Include(x => x.Collections)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        foreach (var consumed in player.BuyLootTableRoll(request.LootTableName))
        {
            context.Set<InventoryItem>().Remove(consumed);
        }

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class BuyLootTableRollRequest
{
    [AmfParam(0)] public string LootTableName { get; set; } = string.Empty;
}

public class BuyLootTableRollRequestValidator : AbstractValidator<BuyLootTableRollRequest>
{
    public BuyLootTableRollRequestValidator()
    {
        RuleFor(x => x.LootTableName).NotEmpty().MaximumLength(64);
    }
}
