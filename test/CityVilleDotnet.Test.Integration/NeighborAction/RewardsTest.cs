using AwesomeAssertions;
using CityVilleDotnet.Api.Services.NeighborAction;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;

namespace CityVilleDotnet.Test.Integration.NeighborAction;

// test_hotel floor 2 randomModifier test_hotel_floor2 -> test_hotel_gift (77 coins)
// floor 1 has none: Player::selectLocalRandomModifiers falls back to the first randomModifiers (test_hotel_floor0, 300 coins)
[Collection("Database")]
public class RewardsTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Theory]
    [InlineData(2, 77)]
    [InlineData(1, 300)]
    public async Task Rewards_HotelFloor_GivesFloorRandomModifierRewards(int floorId, int coins)
    {
        var hotel = Faker.WorldObject(itemName: "test_hotel", className: BuildingClassType.Hotel, state: WorldObjectState.Open, worldFlatId: 42);
        var owner = Faker.Player(world: Faker.World(objects: [hotel]));
        var visitor = Faker.Player();

        await Context.AddRangeAsync(new[] { visitor, owner }, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var goldBefore = visitor.Gold;
        var request = new RewardsRequest { ObjectId = 42, Action = new RewardsActionRequest { Neighbor = owner.Snuid, FloorId = floorId } };

        var response = await new Rewards(Context).HandlePacket(request, visitor.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        visitor.Gold.Should().Be(goldBefore + coins);
    }
}
