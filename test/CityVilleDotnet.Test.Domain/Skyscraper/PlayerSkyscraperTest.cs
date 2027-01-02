using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Domain.Fixtures;

namespace CityVilleDotnet.Test.Domain.Skyscraper;

// test_sky_6 is the last level of test_sky_5 and requires test_sky_coupon
[Collection("Domain")]
public class PlayerSkyscraperTest
{
    [Fact]
    public void Player_GiveSkyscraperCoupon_LastLevel_GivesCouponBoundToBuilding()
    {
        var faker = new Faker();
        var tower = faker.WorldObject(itemName: "test_sky_6", className: BuildingClassType.Skyscraper, worldFlatId: 7);
        var player = faker.Player();

        player.GiveSkyscraperCoupon(tower);

        var coupon = player.Coupons.Should().ContainSingle().Which;
        coupon.Name.Should().Be("test_sky_coupon");
        coupon.WorldFlatId.Should().Be(7);
    }

    [Theory]
    [InlineData("test_sky_5", BuildingClassType.Skyscraper)]
    [InlineData("test_sky_6", BuildingClassType.Municipal)]
    public void Player_GiveSkyscraperCoupon_NotLastLevelSkyscraper_GivesNothing(string itemName, BuildingClassType className)
    {
        var faker = new Faker();
        var player = faker.Player();

        player.GiveSkyscraperCoupon(faker.WorldObject(itemName: itemName, className: className));

        player.Coupons.Should().BeEmpty();
    }

    [Theory]
    [InlineData("test_sky_6", 5, 9)]
    [InlineData("test_sky_6", 7, 7)]
    [InlineData("test_sky_6", null, null)]
    [InlineData("test_sky_5", 5, 5)]
    public void Player_ReassociateSkyscraperCoupon_OnlyMovesCouponOfRemovedBuilding(string itemName, int? couponObjectId, int? expectedObjectId)
    {
        var faker = new Faker();
        var otherTower = faker.WorldObject(itemName: "test_sky_6", className: BuildingClassType.Skyscraper, worldFlatId: 7);
        var placedTower = faker.WorldObject(itemName: itemName, className: BuildingClassType.Skyscraper, worldFlatId: 9);
        var world = faker.World(objects: [otherTower, placedTower]);
        var player = faker.Player(world: world);
        player.GiveCoupon("test_sky_coupon", couponObjectId);

        player.ReassociateSkyscraperCoupon(world, placedTower);

        player.Coupons.Should().ContainSingle().Which.WorldFlatId.Should().Be(expectedObjectId);
    }

    [Fact]
    public void Player_ReassociateSkyscraperCoupon_OtherCoupon_IsNotMoved()
    {
        var faker = new Faker();
        var tower = faker.WorldObject(itemName: "test_sky_6", className: BuildingClassType.Skyscraper, worldFlatId: 9);
        var world = faker.World(objects: [tower]);
        var player = faker.Player(world: world);
        player.GiveCoupon("test_tower_coupon", 5);

        player.ReassociateSkyscraperCoupon(world, tower);

        player.Coupons.Should().ContainSingle().Which.WorldFlatId.Should().Be(5);
    }
}
