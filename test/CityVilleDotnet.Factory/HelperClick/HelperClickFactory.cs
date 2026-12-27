using Bogus;

namespace CityVilleDotnet.Factory.HelperClick;

public static class HelperClickFactory
{
    public static Domain.Entities.HelperClick HelperClick(this Faker faker, int? friendSnuid = null, string? contractName = null, long? clickedAt = null)
    {
        return new Domain.Entities.HelperClick(
            friendSnuid ?? faker.Random.Int(1, 999999),
            contractName ?? faker.Random.String2(64),
            clickedAt ?? faker.Random.Long(1_700_000_000, 1_800_000_000));
    }
}
