using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.TicketService;

public class RedeemTickets(CityVilleDbContext context) : AmfService<RedeemTicketsRequest>
{
    public override async Task<ASObject> HandlePacket(RedeemTicketsRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Tickets.Where(t => t.Theme == request.Theme))
            .Include(x => x.InventoryItems)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        player.RedeemTickets(request.Theme, request.RewardName);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class RedeemTicketsRequest
{
    [AmfParam(0)] public string Theme { get; set; } = string.Empty;
    [AmfParam(1)] public string RewardName { get; set; } = string.Empty;
}

public class RedeemTicketsRequestValidator : AbstractValidator<RedeemTicketsRequest>
{
    public RedeemTicketsRequestValidator()
    {
        RuleFor(x => x.Theme).NotEmpty().MaximumLength(64);
        RuleFor(x => x.RewardName).NotEmpty().MaximumLength(64);
    }
}
