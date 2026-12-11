using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.ResortService;

internal sealed class GuestMessage(CityVilleDbContext context) : AmfService<GuestMessageRequest>
{
    public override async Task<ASObject> HandlePacket(GuestMessageRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .Include(x => x.HotelGuests)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");
        
        var guest = player.GetHotelGuest(player.LastPlayedWorldType, request.HotelId, request.GuestId);

        guest.SetMessage(guest.UgcId >= 0 ? guest.UgcId : player.GetNextUgcObjId(), request.Message);
        
        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class GuestMessageRequest
{
    [AmfParam(1)] public int GuestId { get; set; }
    [AmfParam(2)] public int HotelId { get; set; }
    [AmfParam(3)] public string Message { get; set; } = string.Empty;
}

public class GuestMessageRequestValidator : AbstractValidator<GuestMessageRequest>
{
    public GuestMessageRequestValidator()
    {
        RuleFor(x => x.Message).NotEmpty().MaximumLength(256);
    }
}