using Bogus;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Factory.HotelGuest;

public static class HotelGuestFactory
{
    public static Domain.Entities.HotelGuest HotelGuest(
        this Faker faker,
        int? hotelId = null,
        int? guestSnuid = null,
        int floor = 1,
        WorldType world = WorldType.Main,
        int ugcId = -1,
        string? message = null)
    {
        return new Domain.Entities.HotelGuest(
            world,
            hotelId ?? faker.Random.Int(1, 9999),
            guestSnuid ?? faker.Random.Int(1, 999999),
            floor,
            faker.Random.Long(1_700_000_000, 1_800_000_000),
            ugcId,
            message);
    }
}
