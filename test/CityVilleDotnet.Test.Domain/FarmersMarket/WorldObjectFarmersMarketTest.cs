using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.WorldObject;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Domain.FarmersMarket;

// See test_farmers_market (3600s timerDuration) and test_farmers_market_duration (600s mechanic duration) in TestData/gameSettings.xml
[Collection("Domain")]
public class WorldObjectFarmersMarketTest
{
    private static readonly DateTimeOffset StartTime = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    private static FakeTimeProvider UseFakeTime()
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;
        return time;
    }

    [Fact]
    public void GameItem_GetOpenDuration_UsesTimerDurationWithoutMechanicDuration()
    {
        GameSettingsManager.Instance.GetItem("test_farmers_market")!.GetOpenDuration().Should().Be(3600);
    }

    [Fact]
    public void GameItem_GetOpenDuration_MechanicDuration_OverridesTimerDuration()
    {
        GameSettingsManager.Instance.GetItem("test_farmers_market_duration")!.GetOpenDuration().Should().Be(600);
    }

    [Fact]
    public void WorldObject_OpenFarmersMarket_Closed_SetsCloseTimeAndIncrementsCounter()
    {
        UseFakeTime();
        var faker = new Faker();
        var market = faker.WorldObject(itemName: "test_farmers_market", className: BuildingClassType.SimpleOpenResource);

        market.OpenFarmersMarket(3600, "harvestCount");

        market.HarvestEndTime.Should().Be(StartTime.UtcDateTime.AddSeconds(3600));
        market.GetMechanicCounter("harvestCount").Should().Be(1);
    }

    [Fact]
    public void WorldObject_OpenFarmersMarket_NoCounter_DoesNotCount()
    {
        UseFakeTime();
        var faker = new Faker();
        var market = faker.WorldObject(itemName: "test_farmers_market_duration", className: BuildingClassType.SimpleOpenResource);

        market.OpenFarmersMarket(600, null);

        market.HarvestEndTime.Should().Be(StartTime.UtcDateTime.AddSeconds(600));
        market.MechanicCounters.Should().BeEmpty();
    }

    [Fact]
    public void WorldObject_OpenFarmersMarket_AlreadyOpen_ThrowsException()
    {
        UseFakeTime();
        var faker = new Faker();
        var market = faker.WorldObject(itemName: "test_farmers_market", className: BuildingClassType.SimpleOpenResource);
        market.OpenFarmersMarket(3600, "harvestCount");

        var act = () => market.OpenFarmersMarket(3600, "harvestCount");

        act.Should().Throw<DomainException>();
        market.GetMechanicCounter("harvestCount").Should().Be(1);
    }

    [Fact]
    public void WorldObject_OpenFarmersMarket_AfterCloseTime_ReopensAndCountsAgain()
    {
        var time = UseFakeTime();
        var faker = new Faker();
        var market = faker.WorldObject(itemName: "test_farmers_market", className: BuildingClassType.SimpleOpenResource);
        market.OpenFarmersMarket(3600, "harvestCount");
        time.Advance(TimeSpan.FromSeconds(3601));

        market.OpenFarmersMarket(3600, "harvestCount");

        market.HarvestEndTime.Should().Be(StartTime.UtcDateTime.AddSeconds(3601 + 3600));
        market.GetMechanicCounter("harvestCount").Should().Be(2);
    }

    [Fact]
    public void WorldObject_CloseFarmersMarket_Open_ClearsCloseTime()
    {
        UseFakeTime();
        var faker = new Faker();
        var market = faker.WorldObject(itemName: "test_farmers_market", className: BuildingClassType.SimpleOpenResource);
        market.OpenFarmersMarket(3600, "harvestCount");

        market.CloseFarmersMarket();

        market.HarvestEndTime.Should().BeNull();
        market.GetMechanicCounter("harvestCount").Should().Be(1);
    }

    [Fact]
    public void WorldObject_ToDto_OpenFarmersMarket_SendsOpenHarvestStateAndCounter()
    {
        UseFakeTime();
        var faker = new Faker();
        var market = faker.WorldObject(itemName: "test_farmers_market", className: BuildingClassType.SimpleOpenResource);
        market.OpenFarmersMarket(3600, "harvestCount");

        var dto = market.ToDto();

        var harvestState = dto.MechanicData["harvestState"].Should().BeOfType<TimedHarvestStateDto>().Subject;
        harvestState.State.Should().Be("open");
        harvestState.Timestamp.Should().Be(StartTime.ToUnixTimeSeconds());
        harvestState.EndTimestamp.Should().Be(StartTime.ToUnixTimeSeconds() + 3600);
        dto.MechanicData["harvestCount"].Should().Be(1);
    }

    [Fact]
    public void WorldObject_ToDto_ExpiredFarmersMarket_SendsNoHarvestState()
    {
        var time = UseFakeTime();
        var faker = new Faker();
        var market = faker.WorldObject(itemName: "test_farmers_market", className: BuildingClassType.SimpleOpenResource);
        market.OpenFarmersMarket(3600, "harvestCount");
        time.Advance(TimeSpan.FromSeconds(3600));

        var dto = market.ToDto();

        dto.MechanicData.Should().NotContainKey("harvestState");
    }

    [Fact]
    public void WorldObject_ToDto_NeverOpenedFarmersMarket_SendsNoHarvestState()
    {
        var faker = new Faker();
        var market = faker.WorldObject(itemName: "test_farmers_market", className: BuildingClassType.SimpleOpenResource);

        var dto = market.ToDto();

        dto.MechanicData.Should().NotContainKey("harvestState");
    }
}
