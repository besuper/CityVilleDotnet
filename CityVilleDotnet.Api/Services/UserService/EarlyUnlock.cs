using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.UserService;

public class EarlyUnlock(CityVilleDbContext context) : AmfService<EarlyUnlockRequest>
{
    public override async Task<ASObject> HandlePacket(EarlyUnlockRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .Include(x => x.EarlyUnlocks)
            .Include(x => x.InventoryItems)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        player.UnlockEarlyFeature(request.Name);

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class EarlyUnlockRequest
{
    [AmfParam(0)] public string Name { get; set; } = string.Empty;
}

public class EarlyUnlockRequestValidator : AbstractValidator<EarlyUnlockRequest>
{
    public EarlyUnlockRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(64);
    }
}
