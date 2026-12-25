using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.HotelGuest;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class SendToInventoryTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int ObjectId = 1;

    [Fact]
    public async Task SendToInventory_SocialBusiness_ChecksOutItsGuestsOnly()
    {
        var socialBusiness = Faker.WorldObject(itemName: "test_social_business", className: BuildingClassType.SocialBusiness, state: WorldObjectState.Open, worldFlatId: ObjectId);
        var player = Faker.Player(world: Faker.World(objects: [socialBusiness]));
        var otherBuildingGuest = Faker.HotelGuest(hotelId: ObjectId + 1);
        player.HotelGuests.AddRange([Faker.HotelGuest(hotelId: ObjectId), otherBuildingGuest]);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new SendToInventory(Context).HandlePacket(new SendToInventoryRequest { Building = new BuildingSendToInventoryRequest { Id = ObjectId } }, player.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();
        var guests = await Context.Set<Player>().Where(x => x.Id == player.Id).SelectMany(x => x.HotelGuests).ToListAsync(TestContext.Current.CancellationToken);
        guests.Should().ContainSingle().Which.Id.Should().Be(otherBuildingGuest.Id);
    }
}
