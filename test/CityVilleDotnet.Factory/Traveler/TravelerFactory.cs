using Bogus;

namespace CityVilleDotnet.Factory.Traveler;

public static class TravelerFactory
{
    public static Domain.Entities.Traveler Traveler(this Faker faker)
    {
        return new Domain.Entities.Traveler();
    }

    public static Domain.Entities.Traveler FriendTraveler(this Faker faker, int? friendSnuid = null, long? helpedAt = null)
    {
        return new Domain.Entities.Traveler(
            friendSnuid ?? faker.Random.Int(1, 999999),
            helpedAt ?? faker.Random.Long(1_700_000_000, 1_800_000_000));
    }
}
