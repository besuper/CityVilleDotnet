using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

[Collection("Database")]
public class ToasterTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private async Task<(Player Player, WorldObject Tower)> SeedTower(string? packName)
    {
        var tower = Faker.WorldObject(itemName: "test_tower_3", className: BuildingClassType.Skyscraper, x: 10, y: 10);
        tower.SetMechanicPack(packName);
        var player = Faker.Player(world: Faker.World(objects: [tower]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return (player, tower);
    }

    [Fact]
    public async Task Toaster_ToasterFromMechanicPack_IncrementsCounter()
    {
        var (player, tower) = await SeedTower("test_tower_wonder");
        var request = new ToasterRequest { ObjectId = tower.WorldFlatId, GameMode = "manualWonderStart" };

        var response = await new Toaster(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();
        var storedTower = await Context.Set<WorldObject>().AsNoTracking().Include(x => x.MechanicCounters).SingleAsync(x => x.Id == tower.Id, TestContext.Current.CancellationToken);

        storedTower.GetMechanicCounter("toaster").Should().Be(1);
    }

    [Fact]
    public async Task Toaster_NoMechanicPack_ThrowsException()
    {
        var (player, tower) = await SeedTower(null);
        var request = new ToasterRequest { ObjectId = tower.WorldFlatId, GameMode = "manualWonderStart" };

        var act = () => new Toaster(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>().WithMessage("No toaster mechanic found for test_tower_3*");
    }
}
