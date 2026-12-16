using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.NeighborAction;

internal sealed class HotelVisitClosed(CityVilleDbContext context) : AmfService<HotelVisitClosedRequest>
{
    public override async Task<ASObject> HandlePacket(HotelVisitClosedRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var visitor = await context.Set<Player>()
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");
        var visitedWorld = visitor.VisitedWorldType;

        var owner = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.HotelGuests)
            .Include(x => x.Worlds.Where(w => w.Type == visitedWorld))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId))
            .ThenInclude(x => x.CustomerSources)
            .FirstOrDefaultAsync(x => x.Snuid == request.Action.Neighbor, cancellationToken) ?? throw new Exception($"Hotel owner {request.Action.Neighbor} not found");

        var hotel = owner.GetWorldByType(visitedWorld)?.GetBuildingByClientId(request.ObjectId) ?? throw new Exception($"Can't load world {visitedWorld}");

        switch (request.Action.Operation)
        {
            case "hotelVisitOpen":
                owner.CheckInHotelGuest(visitedWorld, hotel, visitor.Snuid, request.Action.UgcMessage);
                break;
            case "upgradeGuest":
                visitor.UpgradeHotelStay(owner, visitedWorld, hotel, request.Action.FloorId!.Value, request.Action.GiftIndex ?? -1);
                visitor.HandleQuestsProgress("upgradeHotelGuest");

                if (request.Action.FloorId == 0)
                {
                    visitor.HandleQuestsProgress("acceptHotelVIPStatus");
                }

                break;
            case "acceptVIP":
                visitor.AcceptHotelVip(owner, visitedWorld, hotel.WorldFlatId);
                visitor.HandleQuestsProgress("upgradeHotelGuest");
                visitor.HandleQuestsProgress("acceptHotelVIPStatus");
                break;
        }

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
    [AmfParam("neighbor")] public int Neighbor { get; set; }
    [AmfParam("ugcMessage")] public string? UgcMessage { get; set; }
    [AmfParam("floorId")] public int? FloorId { get; set; }
    [AmfParam("giftIndex")] public int? GiftIndex { get; set; }
}

public class HotelVisitClosedRequestValidator : AbstractValidator<HotelVisitClosedRequest>
{
    public HotelVisitClosedRequestValidator()
    {
        RuleFor(x => x.Action.Operation).Must(x => x is "hotelVisitOpen" or "upgradeGuest" or "acceptVIP");
        RuleFor(x => x.Action.UgcMessage).MaximumLength(140);
        RuleFor(x => x.Action.FloorId).NotNull().When(x => x.Action.Operation == "upgradeGuest");
    }
}