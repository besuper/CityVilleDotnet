using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.WorldObject;

[Collection("Domain")]
public class WorldObjectCloneTest
{
    [Fact]
    public void WorldObject_Clone_GrownResidence_IsReplanted()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(className: BuildingClassType.Residence, state: WorldObjectState.Grown, plantTime: 0);
        var before = ServerUtils.GetCurrentTime();

        var clone = residence.Clone(16777300, 10, 20, 0, 5);

        clone.State.Should().Be(WorldObjectState.Planted);
        clone.PlantTime.Should().BeGreaterThanOrEqualTo(before);
        clone.HasGrown().Should().BeFalse();
    }

    [Fact]
    public void WorldObject_Clone_ClosedBusiness_KeepsItsState()
    {
        var faker = new Faker();
        var business = faker.WorldObject(className: BuildingClassType.Business, state: WorldObjectState.Closed);

        var clone = business.Clone(16777300, 10, 20, 0, 5);

        clone.State.Should().Be(WorldObjectState.Closed);
    }
}
