using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using FluorineFx;

namespace CityVilleDotnet.Api.Services.NeighborAction;

internal sealed class Visitors : AmfService
{
    public override Task<ASObject> HandlePacket(object[] @params, Guid userId, CancellationToken cancellationToken)
    {
        // just ack, the rewards are given by the VisitorService.help sent with it
        return Task.FromResult(GatewayService.CreateEmptyResponse());
    }
}
