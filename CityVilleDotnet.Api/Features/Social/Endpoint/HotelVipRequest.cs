using CityVilleDotnet.Api.Common.Identity;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Features.Social.Endpoint;

internal sealed class HotelVipRequest(CityVilleDbContext dbContext) : Endpoint<HotelVipRequestRequest>
{
    public override void Configure()
    {
        Post("/social/hotel-vip-request");
    }

    public override async Task HandleAsync(HotelVipRequestRequest req, CancellationToken ct)
    {
        if (HttpContext.User.GetPlayerId() is not { } playerId)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var guest = await dbContext.Set<Player>().FirstOrDefaultAsync(x => x.Id == playerId, ct);

        if (guest is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var visitedWorld = guest.VisitedWorldType;

        var owner = await dbContext.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.HotelGuests.Where(g => g.HotelId == req.HotelId))
            .Include(x => x.Worlds.Where(w => w.Type == visitedWorld))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == req.HotelId))
            .FirstOrDefaultAsync(x => x.Snuid == req.OwnerId, ct);

        var hotel = owner?.GetWorldByType(visitedWorld)?.GetBuildingById(req.HotelId);

        if (owner is null || hotel is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        guest.RequestHotelVip(owner, visitedWorld, hotel, ServerUtils.TimeProvider.GetUtcNow().UtcDateTime);

        await dbContext.SaveChangesAsync(ct);

        await Send.OkAsync(cancellation: ct);
    }
}

internal sealed class HotelVipRequestRequest
{
    public int HotelId { get; set; }
    public int OwnerId { get; set; }
}