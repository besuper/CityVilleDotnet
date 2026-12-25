using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.WorldObject;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Domain.Harvest;

[Collection("Domain")]
public class WorldObjectEndTsDtoTest
{
    private static readonly DateTimeOffset StartTime = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void WorldObject_ToDto_EndTsMechanicHarvested_SendsTimer()
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(StartTime);
        var deco = new Faker().WorldObject(itemName: "test_end_ts_deco", className: BuildingClassType.Decoration);

        deco.HarvestEndTimer(86400, false);

        Convert.ToInt64(deco.ToDto().MechanicData["endTS"]).Should().Be(StartTime.AddSeconds(86400).ToUnixTimeSeconds());
    }

    [Fact]
    public void WorldObject_ToDto_EndTsMechanicNeverHarvested_SendsNoTimer()
    {
        var deco = new Faker().WorldObject(itemName: "test_end_ts_deco", className: BuildingClassType.Decoration);

        deco.ToDto().MechanicData.Should().NotContainKey("endTS");
    }

    [Fact]
    public void WorldObject_ToDto_OtherHarvestMechanic_SendsNoEndTs()
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(StartTime);
        var skyscraper = new Faker().WorldObject(itemName: "test_skyscraper", className: BuildingClassType.Skyscraper);

        skyscraper.HarvestEndTimer(3600, false);

        skyscraper.ToDto().MechanicData.Should().ContainKey("harvestEndTS").And.NotContainKey("endTS");
    }
}
