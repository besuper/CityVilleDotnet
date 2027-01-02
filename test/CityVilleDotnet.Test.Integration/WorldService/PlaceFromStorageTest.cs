using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class PlaceFromStorageTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int PlacedTempId = 16777288;

    [Fact]
    public async Task PlaceFromStorage_RoadReshapedByClient_TakesStoredRoad()
    {
        var player = Faker.Player();
        player.AddItem("road", 20, "deco_2");

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var request = new PlaceFromStorageRequest
        {
            Building = new BuildingPlaceFromStorageRequest
            {
                ItemName = "test_road-2",
                Id = PlacedTempId,
                ClassName = BuildingClassType.Road,
                State = WorldObjectState.Static,
                Direction = 1,
                Position = new PerformActionPositionRequest { X = -8, Y = 22 }
            }
        };

        var response = await new PlaceFromStorage(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();
        var road = await Context.Set<InventoryItem>().AsNoTracking().SingleAsync(x => x.Name == "road", TestContext.Current.CancellationToken);
        road.Amount.Should().Be(19);

        var placed = await Context.Set<WorldObject>().AsNoTracking().SingleAsync(x => x.TempId == PlacedTempId, TestContext.Current.CancellationToken);
        placed.ItemName.Should().Be("test_road-2");
    }

    [Fact]
    public async Task PlaceFromStorage_Skyscraper_KeepsItsCoupon()
    {
        var player = Faker.Player();
        player.AddItem("test_sky_6", 1, "deco_2", Faker.WorldObject(itemName: "test_sky_6", className: BuildingClassType.Skyscraper, worldFlatId: 500));
        player.GiveCoupon("test_sky_coupon", 500);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var request = new PlaceFromStorageRequest
        {
            Building = new BuildingPlaceFromStorageRequest
            {
                ItemName = "test_sky_6",
                Id = PlacedTempId,
                ClassName = BuildingClassType.Skyscraper,
                State = WorldObjectState.Static,
                Position = new PerformActionPositionRequest { X = 10, Y = 10 }
            }
        };

        await new PlaceFromStorage(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();
        var placed = await Context.Set<WorldObject>().AsNoTracking().SingleAsync(x => x.TempId == PlacedTempId, TestContext.Current.CancellationToken);
        var coupon = await Context.Set<Coupon>().AsNoTracking().SingleAsync(x => x.Name == "test_sky_coupon", TestContext.Current.CancellationToken);

        placed.WorldFlatId.Should().NotBe(500);
        placed.MechanicPackName.Should().Be("test_tower_wonder");
        coupon.WorldFlatId.Should().Be(placed.WorldFlatId);
    }
}
