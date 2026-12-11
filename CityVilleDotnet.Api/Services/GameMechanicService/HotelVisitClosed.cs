using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

internal sealed class HotelVisitClosed(CityVilleDbContext context) : AmfService<HotelVisitClosedRequest>
{
    public override async Task<ASObject> HandlePacket(HotelVisitClosedRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .Include(x => x.HotelGuests.Where(g => g.HotelId == request.ObjectId))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        player.GrantHotelVip(player.LastPlayedWorldType, request.ObjectId, request.Action.GuestId);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class HotelVisitClosedRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(3)] public HotelVisitClosedActionRequest Action { get; set; } = new();
}

public class HotelVisitClosedActionRequest
{
    [AmfParam("operation")] public string Operation { get; set; } = string.Empty;
    [AmfParam("guestId")] public int GuestId { get; set; }
}

public class HotelVisitClosedRequestValidator : AbstractValidator<HotelVisitClosedRequest>
{
    public HotelVisitClosedRequestValidator()
    {
        RuleFor(x => x.Action.Operation).Equal("grantVIP");
    }
}
