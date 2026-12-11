using System.Text.Json.Serialization;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.GameEntities;

public class OrderDto
{
    [JsonPropertyName("senderID")] public string SenderId { get; set; } = string.Empty;

    [JsonPropertyName("recipientID")] public string RecipientId { get; set; } = string.Empty;

    [JsonPropertyName("timeSent")] public long TimeSent { get; set; }

    [JsonPropertyName("lastTimeReminded")] public long LastTimeReminded { get; set; }

    [JsonPropertyName("orderType")] public string OrderType { get; set; } = string.Empty;

    [JsonPropertyName("orderState")] public string OrderState { get; set; } = string.Empty;

    [JsonPropertyName("transmissionStatus")] public string TransmissionStatus { get; set; } = string.Empty;
}

public class LotOrderDto : OrderDto
{
    [JsonPropertyName("lotId")] public int LotId { get; set; }

    [JsonPropertyName("resourceType")] public required string ResourceType { get; set; }

    [JsonPropertyName("orderResourceName")] public required string OrderResourceName { get; set; }

    [JsonPropertyName("constructionCount")] public int ConstructionCount { get; set; }

    [JsonPropertyName("offsetX")] public int? OffsetX { get; set; }

    [JsonPropertyName("offsetY")] public int? OffsetY { get; set; }
}

public class VisitorHelpOrderDto : OrderDto
{
    [JsonPropertyName("helpTargets")] public required int[] HelpTargets { get; set; }

    [JsonPropertyName("status")] public required string Status { get; set; }
}

public class UgcDto
{
    [JsonPropertyName("sender")] public required string Sender { get; set; }

    [JsonPropertyName("payload")] public required string Payload { get; set; }
}

public class HotelOrderDto
{
    [JsonPropertyName("hotelId")] public int HotelId { get; set; }

    [JsonPropertyName("floorId")] public int FloorId { get; set; }

    [JsonPropertyName("timestamp")] public long Timestamp { get; set; }

    [JsonPropertyName("vipStatus")] public int VipStatus { get; set; }

    [JsonPropertyName("gotGift")] public int GotGift { get; set; }

    [JsonPropertyName("ugcId")] public int UgcId { get; set; }

    [JsonPropertyName("reported")] public required int[] Reported { get; set; }
}

public static class OrderDtoMapper
{
    // orderType -> transmissionStatus -> orderState -> other user id -> order
    public static Dictionary<string, object> ToOrdersDto(this Player model)
    {
        var root = new Dictionary<string, Dictionary<string, Dictionary<string, Dictionary<string, OrderDto>>>>();

        // TODO: Add TrainOrder
        foreach (var order in model.LotOrders.Where(x => x.OrderState == OrderState.Pending || (x.OrderState == OrderState.Accepted && x.TransmissionStatus == TransmissionStatus.Sent)))
        {
            AddOrder(root, order, new LotOrderDto
            {
                LotId = order.LotId,
                ResourceType = order.ResourceType,
                OrderResourceName = order.OrderResourceName,
                ConstructionCount = order.ConstructionCount,
                OffsetX = order.OffsetX,
                OffsetY = order.OffsetY
            });
        }

        foreach (var order in model.VisitorHelpOrders)
        {
            AddOrder(root, order, new VisitorHelpOrderDto
            {
                HelpTargets = order.HelpTargets,
                Status = order.Status.ToDescriptionString()
            });
        }

        var orders = root.ToDictionary(x => x.Key, object (x) => x.Value);

        foreach (var (orderType, hotelOrders) in model.ToHotelOrdersDto(model.LastPlayedWorldType))
        {
            orders[orderType] = hotelOrders;
        }

        return orders;
    }

    // order_hotel -> received -> accepted -> h<hotelId> -> guest uid -> order
    public static Dictionary<string, object> ToHotelOrdersDto(this Player model, WorldType world)
    {
        var guests = model.HotelGuests.Where(x => x.World == world).ToList();

        if (guests.Count == 0)
        {
            return [];
        }

        var byHotel = guests
            .GroupBy(x => x.HotelId)
            .ToDictionary(g => $"h{g.Key}", g => g.ToDictionary(x => x.GuestSnuid.ToString(), x => new HotelOrderDto
            {
                HotelId = x.HotelId,
                FloorId = x.Floor,
                Timestamp = x.Timestamp,
                VipStatus = (int)x.VipStatus,
                GotGift = x.GotGift,
                UgcId = x.UgcId,
                Reported = x.Reported
            }));

        return new Dictionary<string, object>
        {
            [OrderType.Hotel.ToDescriptionString()] = new Dictionary<string, object>
            {
                [TransmissionStatus.Received.ToDescriptionString()] = new Dictionary<string, object>
                {
                    [OrderState.Accepted.ToDescriptionString()] = byHotel
                }
            }
        };
    }

    public static Dictionary<string, object> ToUgcMapDto(this Player model)
    {
        var map = model.HotelGuests
            .Where(x => x.UgcId >= 0 && x.Message is not null)
            .ToDictionary(x => x.UgcId.ToString(), object (x) => new UgcDto { Sender = x.GuestSnuid.ToString(), Payload = x.Message! });

        map["nextUGCObjID"] = model.GetNextUgcObjId();

        return map;
    }

    private static void AddOrder(Dictionary<string, Dictionary<string, Dictionary<string, Dictionary<string, OrderDto>>>> root, CommonOrder order, OrderDto dto)
    {
        dto.SenderId = order.SenderId;
        dto.RecipientId = order.RecipientId;
        dto.TimeSent = order.TimeSent;
        dto.LastTimeReminded = order.LastTimeReminded;
        dto.OrderType = order.OrderType.ToDescriptionString();
        dto.OrderState = order.OrderState.ToDescriptionString();
        dto.TransmissionStatus = order.TransmissionStatus.ToDescriptionString();

        var otherUserId = order.TransmissionStatus == TransmissionStatus.Received ? order.SenderId : order.RecipientId;

        var byTransmission = GetOrAdd(root, dto.OrderType);
        var byState = GetOrAdd(byTransmission, dto.TransmissionStatus);
        var byOtherUser = GetOrAdd(byState, dto.OrderState);

        byOtherUser[otherUserId] = dto;
    }

    private static T GetOrAdd<T>(Dictionary<string, T> dictionary, string key) where T : new()
    {
        if (!dictionary.TryGetValue(key, out var value))
        {
            value = new T();
            dictionary[key] = value;
        }

        return value;
    }
}
