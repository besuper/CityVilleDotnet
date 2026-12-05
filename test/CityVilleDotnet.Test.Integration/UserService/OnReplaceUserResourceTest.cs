using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.UserService;

[Collection("Database")]
public class OnReplaceUserResourceTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int ReplacedId = 1;

    [Fact]
    public async Task OnReplaceUserResource_LevelUp_RefillsEnergyWithModifiers()
    {
        var decoration = Faker.WorldObject(className: BuildingClassType.Decoration, worldFlatId: ReplacedId);
        var powerPlant = Faker.WorldObject(worldFlatId: 2);
        powerPlant.Supply(0, [5], 0);
        var player = Faker.Player(world: Faker.World(objects: [decoration, powerPlant]));
        player.SetGold(100);
        player.AddXp(3);
        player.SetEnergy(3);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var request = new OnReplaceUserResourceRequest { WorldOwnerId = player.Snuid, PlayerUid = player.Snuid, OldResourceId = ReplacedId, NewResourceName = "test_xp_decoration" };
        var response = await new OnReplaceUserResource(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();
        var updated = await Context.Set<Player>().AsNoTracking().SingleAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        updated.Level.Should().Be(2);
        updated.Energy.Should().Be(18);
    }
}
