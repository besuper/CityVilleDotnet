using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

internal sealed class HotelInterface(CityVilleDbContext context) : AmfService<HotelInterfaceRequest>
{
    public override async Task<ASObject> HandlePacket(HotelInterfaceRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId))
            .ThenInclude(x => x.CustomerSources)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        player.BuyHotelGuests(player.GetWorld().GetBuildingByClientId(request.ObjectId));

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class HotelInterfaceRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(3)] public HotelInterfaceActionRequest Action { get; set; } = new();
}

public class HotelInterfaceActionRequest
{
    [AmfParam("operation")] public string Operation { get; set; } = string.Empty;
}

public class HotelInterfaceRequestValidator : AbstractValidator<HotelInterfaceRequest>
{
    public HotelInterfaceRequestValidator()
    {
        RuleFor(x => x.Action.Operation).Equal("buyGuest");
    }
}