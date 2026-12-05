using System.Collections;
using System.Security.Claims;
using AwesomeAssertions;
using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Common.Identity;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Franchise;
using CityVilleDotnet.Factory.FranchiseLocation;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Persistence;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluentValidation;
using FluorineFx;
using FluorineFx.IO;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CityVilleDotnet.Test.Integration.Gateway;

[Collection("Database")]
public class GatewayServiceTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string NeighborUid = "10686";

    private async Task<(HttpContext HttpContext, List<ASObject> Responses)> SendBatch(Guid? playerId, params (string FunctionName, object[] Params)[] calls)
    {
        var apiAssembly = typeof(GatewayService).Assembly;
        GatewayService.InitializeHandlers(apiAssembly);

        var services = new ServiceCollection();
        services.AddSingleton(Context);
        foreach (var type in apiAssembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && t.IsSubclassOf(typeof(AmfService))))
        {
            services.AddScoped(type);
        }
        services.AddValidatorsFromAssembly(apiAssembly);
        var serviceProvider = services.BuildServiceProvider();

        var items = calls.Select(object (call, index) => new ASObject { ["functionName"] = call.FunctionName, ["params"] = call.Params, ["sequence"] = index }).ToArray();
        var request = new AMFMessage(3);
        request.AddBody(new AMFBody("BaseService.dispatchBatch", "/1", new object[] { new ASObject(), items }));
        var requestStream = new MemoryStream();
        new AMFSerializer(requestStream).WriteMessage(request);
        requestStream.Position = 0;

        var claims = playerId is null ? [] : new[] { new Claim(PlayerClaims.PlayerId, playerId.Value.ToString()) };
        var endpoint = FastEndpoints.Factory.Create<GatewayService>(ctx =>
        {
            ctx.RequestServices = serviceProvider;
            ctx.Request.Body = requestStream;
            ctx.Response.Body = new MemoryStream();
            ctx.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        }, serviceProvider, Context, NullLogger<GatewayService>.Instance);

        await endpoint.HandleAsync(TestContext.Current.CancellationToken);

        var responseBody = endpoint.HttpContext.Response.Body;
        if (responseBody.Length == 0)
        {
            return (endpoint.HttpContext, []);
        }

        responseBody.Position = 0;
        var message = new AMFDeserializer(responseBody).ReadAMFMessage();
        var data = (IEnumerable)((ASObject)message.Bodies[0].Content)["data"];
        return (endpoint.HttpContext, data.Cast<ASObject>().ToList());
    }

    private async Task<Player> SeedFranchisePlayer()
    {
        var location = Faker.FranchiseLocation();
        location.Uid = NeighborUid;
        location.TimeLastOperated = 1796352213;
        location.TimeLastSupplied = 1796330563;

        var player = Faker.Player();
        player.SetGoods(100);
        player.Franchises.Add(Faker.Franchise(franchiseType: "test_bus_upgradable"));
        player.Franchises.Add(Faker.Franchise(franchiseType: "test_bus_goods", locations: [location]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    [Fact]
    public async Task Gateway_NoPlayerClaim_ReturnsUnauthorized()
    {
        var (httpContext, responses) = await SendBatch(null, ("FranchiseService.onCollectDailyBonus", ["test_bus_upgradable"]));

        httpContext.Response.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        responses.Should().BeEmpty();
    }

    [Fact]
    public async Task Gateway_UnknownFunction_ReturnsEmptySuccess()
    {
        var player = await SeedFranchisePlayer();

        var (_, responses) = await SendBatch(player.Id, ("UserService.doesNotExist", []));

        responses.Should().ContainSingle().Which["errorType"].Should().Be((int)GameErrorType.NoError);
    }

    [Fact]
    public async Task Gateway_InvalidRequest_ReturnsInvalidDataWithValidationMessage()
    {
        var player = await SeedFranchisePlayer();

        var (_, responses) = await SendBatch(player.Id, ("CollectionsService.addToWishlist", [""]));

        var response = responses.Should().ContainSingle().Subject;
        response["errorType"].Should().Be((int)GameErrorType.InvalidData);
        ((string)response["errorData"]).Should().Contain("ItemName");
    }

    [Fact]
    public async Task Gateway_DomainException_ReturnsItsReasonAndMessage()
    {
        var player = await SeedFranchisePlayer();

        var (_, responses) = await SendBatch(player.Id, ("FranchiseService.onSupply", ["test_unknown_franchise", NeighborUid]));

        var response = responses.Should().ContainSingle().Subject;
        response["errorType"].Should().Be((int)GameErrorType.InvalidData);
        ((string)response["errorData"]).Should().Contain("test_unknown_franchise");
    }

    [Fact]
    public async Task Gateway_FailingCall_DoesNotStopTheBatch()
    {
        var player = await SeedFranchisePlayer();

        var (_, responses) = await SendBatch(player.Id,
            ("CollectionsService.addToWishlist", ["test_unknown_item"]),
            ("FranchiseService.onCollectDailyBonus", ["test_bus_upgradable"]));

        responses.Select(x => x["errorType"]).Should().Equal((int)GameErrorType.InvalidData, (int)GameErrorType.NoError);
    }

    [Fact]
    public async Task Gateway_BatchOnSameDbContext_EachCallOnlySeesWhatItLoaded()
    {
        var player = await SeedFranchisePlayer();

        var (_, responses) = await SendBatch(player.Id,
            ("FranchiseService.onCollectDailyBonus", ["test_bus_upgradable"]),
            ("FranchiseService.onSupply", ["test_bus_goods", NeighborUid]));

        responses.Select(x => x["errorType"]).Should().Equal((int)GameErrorType.NoError, (int)GameErrorType.NoError);

        Context.ChangeTracker.Clear();
        var supplied = await Context.Set<FranchiseLocation>().AsNoTracking().SingleAsync(x => x.Uid == NeighborUid, TestContext.Current.CancellationToken);
        supplied.TimeLastSupplied.Should().BeGreaterThan(1796352213);
    }
}
