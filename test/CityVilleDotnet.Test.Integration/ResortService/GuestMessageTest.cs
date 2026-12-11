using AwesomeAssertions;
using CityVilleDotnet.Api.Services.ResortService;
using CityVilleDotnet.Factory.HotelGuest;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;

namespace CityVilleDotnet.Test.Integration.ResortService;

// HotelGuestsCell: the hotel owner edits the message of one of its guests
[Collection("Database")]
public class GuestMessageTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task GuestMessage_GuestWithoutMessage_GivesNextUgcId()
    {
        var owner = Faker.Player();
        var guest = Faker.HotelGuest(hotelId: 42, guestSnuid: 100);
        owner.HotelGuests.AddRange([guest, Faker.HotelGuest(hotelId: 7, ugcId: 3, message: "old")]);

        await Context.AddAsync(owner, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new GuestMessageRequest { GuestId = 100, HotelId = 42, Message = "new" };

        var response = await new GuestMessage(Context).HandlePacket(request, owner.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        guest.UgcId.Should().Be(4);
        guest.Message.Should().Be("new");
    }

    [Fact]
    public async Task GuestMessage_GuestWithMessage_KeepsItsUgcId()
    {
        var owner = Faker.Player();
        var guest = Faker.HotelGuest(hotelId: 42, guestSnuid: 100, ugcId: 1, message: "old");
        owner.HotelGuests.AddRange([guest, Faker.HotelGuest(hotelId: 7, ugcId: 3, message: "other")]);

        await Context.AddAsync(owner, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new GuestMessageRequest { GuestId = 100, HotelId = 42, Message = "new" };

        await new GuestMessage(Context).HandlePacket(request, owner.Id, TestContext.Current.CancellationToken);

        guest.UgcId.Should().Be(1);
        guest.Message.Should().Be("new");
    }
}
