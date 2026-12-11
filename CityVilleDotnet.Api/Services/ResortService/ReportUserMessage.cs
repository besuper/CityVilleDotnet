using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.ResortService;

internal sealed class ReportUserMessage(CityVilleDbContext context) : AmfService<ReportUserMessageRequest>
{
    public override async Task<ASObject> HandlePacket(ReportUserMessageRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var reporterSnuid = await context.Set<Player>()
            .Where(x => x.Id == playerId)
            .Select(x => x.Snuid)
            .FirstAsync(cancellationToken);

        var owner = await context.Set<Player>()
            .Include(x => x.HotelGuests.Where(g => g.GuestSnuid == request.GuestId))
            .FirstOrDefaultAsync(x => x.Snuid == request.OwnerId, cancellationToken) ?? throw new Exception($"Hotel owner {request.OwnerId} not found");
        
        foreach (var guest in owner.HotelGuests.Where(x => x.GuestSnuid == request.GuestId))
        {
            guest.Report(reporterSnuid);
        }

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class ReportUserMessageRequest
{
    [AmfParam(0)] public int OwnerId { get; set; }
    [AmfParam(1)] public int GuestId { get; set; }
}
