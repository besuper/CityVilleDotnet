using AwesomeAssertions;
using CityVilleDotnet.Api.Services.ResortService;
using CityVilleDotnet.Factory.HotelGuest;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;

namespace CityVilleDotnet.Test.Integration.ResortService;

// FriendNPCSlidePick: the visitor reports the message of another guest of the visited hotel
[Collection("Database")]
public class ReportUserMessageTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task ReportUserMessage_ReportsTargetGuestOnly()
    {
        var owner = Faker.Player();
        var reporter = Faker.Player();
        var reported = Faker.HotelGuest(hotelId: 42, guestSnuid: 100, ugcId: 0, message: "spam");
        var other = Faker.HotelGuest(hotelId: 42, guestSnuid: 101);
        owner.HotelGuests.AddRange([reported, other]);

        await Context.AddRangeAsync(new[] { owner, reporter }, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new ReportUserMessageRequest { OwnerId = owner.Snuid, GuestId = 100 };

        var response = await new ReportUserMessage(Context).HandlePacket(request, reporter.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        reported.Reported.Should().Equal(reporter.Snuid);
        other.Reported.Should().BeEmpty();
    }
}
