using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using FluorineFx;

namespace CityVilleDotnet.Api.Services.UserService;

internal sealed class ClearRollCallArrays : AmfService
{
    public override Task<ASObject> HandlePacket(object[] @params, Guid userId, CancellationToken cancellationToken)
    {
        // TODO: Maybe implement roll call later
        return Task.FromResult(GatewayService.CreateEmptyResponse());
    }
}
