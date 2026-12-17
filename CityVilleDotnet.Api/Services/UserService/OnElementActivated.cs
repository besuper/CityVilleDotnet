using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.UserService;

public class OnElementActivated(CityVilleDbContext context) : AmfService<OnElementActivatedRequest>
{
    public override async Task<ASObject> HandlePacket(OnElementActivatedRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .Include(x => x.Timestamps.Where(t => request.ElementNames.Contains(t.Name)))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");
        
        player.UpdateTracking();
        player.SetTimestamps(request.ElementNames, ServerUtils.GetCurrentTimeSeconds());

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class OnElementActivatedRequest
{
    [AmfParam(0)] public string[] ElementNames { get; set; } = [];
}

public class OnElementActivatedRequestValidator : AbstractValidator<OnElementActivatedRequest>
{
    public OnElementActivatedRequestValidator()
    {
        RuleForEach(x => x.ElementNames).NotEmpty().MaximumLength(25);
    }
}
