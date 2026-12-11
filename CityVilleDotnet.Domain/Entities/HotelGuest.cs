using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public class HotelGuest
{
    public int Id { get; private set; }
    public WorldType World { get; private set; }
    public int HotelId { get; private set; }
    public int GuestSnuid { get; private set; }
    public int Floor { get; private set; }
    public long Timestamp { get; private set; }
    public HotelVipStatus VipStatus { get; private set; }
    public int GotGift { get; private set; } = -1;
    public int UgcId { get; private set; } = -1;
    public string? Message { get; private set; }
    public int[] Reported { get; private set; } = [];

    private HotelGuest()
    {
    }

    public HotelGuest(WorldType world, int hotelId, int guestSnuid, int floor, long timestamp, int ugcId, string? message)
    {
        World = world;
        HotelId = hotelId;
        GuestSnuid = guestSnuid;
        Floor = floor;
        Timestamp = timestamp;
        UgcId = ugcId;
        Message = message;
    }

    public void MoveToFloor(int floor, int giftIndex)
    {
        Floor = floor;
        GotGift = giftIndex;
    }

    public void RequestVip()
    {
        if (VipStatus != HotelVipStatus.NotRequested)
        {
            throw new DomainException(GameErrorType.InvalidState);
        }

        VipStatus = HotelVipStatus.Requested;
    }

    public void GrantVip()
    {
        if (VipStatus < HotelVipStatus.Granted)
        {
            VipStatus = HotelVipStatus.Granted;
        }
    }

    public void AcceptVip()
    {
        if (VipStatus != HotelVipStatus.Granted)
        {
            throw new DomainException(GameErrorType.InvalidState);
        }

        VipStatus = HotelVipStatus.Accepted;
    }

    public void SetMessage(int ugcId, string message)
    {
        UgcId = ugcId;
        Message = message;
    }

    public void Report(int reporterSnuid)
    {
        if (!Reported.Contains(reporterSnuid))
        {
            Reported = [..Reported, reporterSnuid];
        }
    }
}
