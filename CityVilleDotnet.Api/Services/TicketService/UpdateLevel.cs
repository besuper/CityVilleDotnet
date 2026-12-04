using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.TicketService;

public class UpdateLevel(CityVilleDbContext context) : AmfService<UpdateLevelRequest>
{
    public override async Task<ASObject> HandlePacket(UpdateLevelRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .Include(x => x.Tickets.Where(t => t.Theme == request.Theme))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        player.UpdateTicketLevel(request.Theme);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class UpdateLevelRequest
{
    [AmfParam(0)] public string Theme { get; set; } = string.Empty;
}

public class UpdateLevelRequestValidator : AbstractValidator<UpdateLevelRequest>
{
    public UpdateLevelRequestValidator()
    {
        RuleFor(x => x.Theme).NotEmpty().MaximumLength(64);
    }
}
