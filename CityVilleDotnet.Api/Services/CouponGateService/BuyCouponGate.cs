using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.CouponGateService;

public class BuyCouponGate(CityVilleDbContext context) : AmfService<BuyCouponGateRequest>
{
    public override async Task<ASObject> HandlePacket(BuyCouponGateRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .Include(x => x.Coupons)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        player.BuyCouponGate(request.ItemName, request.GateName);

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class BuyCouponGateRequest
{
    [AmfParam(0)] public string ItemName { get; set; } = string.Empty;
    [AmfParam(1)] public string GateName { get; set; } = string.Empty;
}

public class BuyCouponGateRequestValidator : AbstractValidator<BuyCouponGateRequest>
{
    public BuyCouponGateRequestValidator()
    {
        RuleFor(x => x.ItemName).NotEmpty().MaximumLength(64);
        RuleFor(x => x.GateName).NotEmpty().MaximumLength(64);
    }
}
