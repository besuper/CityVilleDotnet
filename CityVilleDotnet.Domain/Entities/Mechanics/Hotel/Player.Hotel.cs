using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public List<HotelGuest> HotelGuests { get; private set; } = [];

    public void CheckInHotelGuest(WorldType world, WorldObject hotel, int guestSnuid, string? message)
    {
        var gameItem = GameSettingsManager.Instance.GetItem(hotel.ItemName) ?? throw new DomainException(GameErrorType.InvalidState, $"Can't find hotel with {hotel.ItemName}");
        var floor = gameItem.GetDefaultHotelFloorId();
        var guests = HotelGuests.Where(x => x.World == world && x.HotelId == hotel.WorldFlatId).ToList();

        if (!hotel.IsOpenForGuests()
            || guests.Count >= GameSettingsManager.Instance.GetSettings().HotelGuestAmount
            || guests.Any(x => x.GuestSnuid == guestSnuid)
            || guests.Count(x => x.Floor == floor) >= (gameItem.GetHotelFloor(floor)?.RoomCount ?? 0))
        {
            throw new DomainException(GameErrorType.InvalidState);
        }

        var ugcId = string.IsNullOrEmpty(message) ? -1 : GetNextUgcObjId();

        HotelGuests.Add(new HotelGuest(world, hotel.WorldFlatId, guestSnuid, floor, ServerUtils.GetCurrentTimeSeconds(), ugcId, string.IsNullOrEmpty(message) ? null : message));

        var bonus = gameItem.GetHotelFloor(floor)?.GuestUpgradeBonus ?? 0;

        hotel.UpdateVisits(bonus);
        hotel.AddCustomerSource("friend", bonus);
    }

    // VisitorCheckinMechanic::doGuestUpgrade + guestVisitorUpgrade
    public void UpgradeHotelStay(Player owner, WorldType world, WorldObject hotel, int floorId, int giftIndex)
    {
        var gameItem = GameSettingsManager.Instance.GetItem(hotel.ItemName) ?? throw new DomainException(GameErrorType.InvalidState, $"Can't find hotel with {hotel.ItemName}");
        var floor = gameItem.GetHotelFloor(floorId) ?? throw new DomainException(GameErrorType.InvalidData);
        var guest = owner.GetHotelGuest(world, hotel.WorldFlatId, Snuid);
        var previousBonus = gameItem.GetHotelFloor(guest.Floor)?.GuestUpgradeBonus ?? 0;

        if (floorId != 0 || guest.VipStatus != HotelVipStatus.Accepted)
        {
            RemoveCoins(floor.UpgradeCost);
            RemoveCash(floor.UpgradeCash);
        }

        guest.MoveToFloor(floorId, giftIndex);
        hotel.UpdateVisits(floor.GuestUpgradeBonus - previousBonus);
        hotel.AddCustomerSource("friend", floor.GuestUpgradeBonus - previousBonus);
    }

    public void AcceptHotelVip(Player owner, WorldType world, int hotelId)
    {
        owner.GetHotelGuest(world, hotelId, Snuid).AcceptVip();
    }

    public void RequestHotelVip(Player owner, WorldType world, WorldObject hotel, DateTime now)
    {
        owner.HotelGuests.FirstOrDefault(x => x.World == world && x.HotelId == hotel.WorldFlatId && x.GuestSnuid == Snuid)?.RequestVip();

        SocialPosts.Add(SocialPost.CreateHotelVipRequest(this, owner, world, hotel, now));
    }

    public void GrantHotelVip(WorldType world, int hotelId, int guestSnuid)
    {
        GetHotelGuest(world, hotelId, guestSnuid).GrantVip();
    }

    public void BuyHotelGuests(WorldObject hotel)
    {
        var gameItem = GameSettingsManager.Instance.GetItem(hotel.ItemName) ?? throw new DomainException(GameErrorType.InvalidState, $"Can't find hotel with {hotel.ItemName}");
        var customersReq = gameItem.GetHotelCustomersReq();
        var missing = customersReq - (hotel.Visits ?? 0);

        if (hotel.State != WorldObjectState.Open || missing <= 0)
        {
            throw new DomainException(GameErrorType.InvalidState);
        }

        var cost = (int)Math.Ceiling(missing * (double)(gameItem.GuestFillCost ?? 0) / customersReq);

        if (Cash <= cost)
        {
            throw new DomainException(GameErrorType.NotEnoughMoney);
        }

        RemoveCash(cost);
        hotel.UpdateVisits(missing);
        hotel.AddCustomerSource("purchased", missing);
    }

    public double GetGuestsHarvestMultiplier(WorldType world, WorldObject hotel, GameItem item)
    {
        var bonus = HotelGuests
            .Where(x => x.World == world && x.HotelId == hotel.WorldFlatId)
            .Sum(x => item.GetHotelFloor(x.Floor)?.SocialBusinessHarvestBonus ?? 0);

        return 1 + bonus / 100.0;
    }

    public void CheckOutHotel(WorldType world, WorldObject hotel)
    {
        HotelGuests.RemoveAll(x => x.World == world && x.HotelId == hotel.WorldFlatId);

        hotel.ClearCustomerSources();
    }

    public int GetNextUgcObjId()
    {
        return HotelGuests.Select(x => x.UgcId).DefaultIfEmpty(-1).Max() + 1;
    }

    public HotelGuest GetHotelGuest(WorldType world, int hotelId, int guestSnuid)
    {
        return HotelGuests.FirstOrDefault(x => x.World == world && x.HotelId == hotelId && x.GuestSnuid == guestSnuid) ?? throw new DomainException(GameErrorType.InvalidState);
    }
}