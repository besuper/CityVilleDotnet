using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using FluorineFx;

namespace CityVilleDotnet.Api.Services.NeighborAction;

internal sealed class GlobalTableModifiers : AmfService
{
    public override Task<ASObject> HandlePacket(object[] @params, Guid userId, CancellationToken cancellationToken)
    {
        // just ack
        return Task.FromResult(GatewayService.CreateEmptyResponse());
    }
}
