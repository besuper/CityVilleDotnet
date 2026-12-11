using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.HotelGuest;
using CityVilleDotnet.Factory.Player;

namespace CityVilleDotnet.Test.Domain.Hotel;

[Collection("Domain")]
public class HotelOrderDtoTest
{
    [Fact]
    public void Player_ToHotelOrdersDto_KeepsOnlyRequestedWorldGuestsGroupedByHotel()
    {
        var faker = new Faker();
        var player = faker.Player();
        var guest = faker.HotelGuest(hotelId: 5, guestSnuid: 100, floor: 2);
        player.HotelGuests.AddRange([guest, faker.HotelGuest(hotelId: 6, world: WorldType.Downtown)]);

        var dto = player.ToHotelOrdersDto(WorldType.Main);

        var accepted = dto["order_hotel"].Should().BeAssignableTo<Dictionary<string, object>>().Subject["received"]
            .Should().BeAssignableTo<Dictionary<string, object>>().Subject["accepted"]
            .Should().BeAssignableTo<IDictionary<string, Dictionary<string, HotelOrderDto>>>().Subject;
        accepted.Keys.Should().Equal("h5");
        var order = accepted["h5"]["100"];
        order.HotelId.Should().Be(5);
        order.FloorId.Should().Be(2);
        order.UgcId.Should().Be(-1);
    }

    [Fact]
    public void Player_ToHotelOrdersDto_NoGuestInWorld_ReturnsEmpty()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.HotelGuests.Add(faker.HotelGuest(world: WorldType.Downtown));

        player.ToHotelOrdersDto(WorldType.Main).Should().BeEmpty();
    }

    [Fact]
    public void Player_ToUgcMapDto_SendsMessagesAndNextId()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.HotelGuests.AddRange([faker.HotelGuest(guestSnuid: 100, ugcId: 3, message: "hello"), faker.HotelGuest()]);

        var map = player.ToUgcMapDto();

        map.Keys.Should().BeEquivalentTo("3", "nextUGCObjID");
        var ugc = map["3"].Should().BeOfType<UgcDto>().Subject;
        ugc.Sender.Should().Be("100");
        ugc.Payload.Should().Be("hello");
        map["nextUGCObjID"].Should().Be(4);
    }
}
