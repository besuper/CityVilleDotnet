using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.UserService;

public class UpdateVisitorCenterMessage(CityVilleDbContext context) : AmfService<UpdateVisitorCenterMessageRequest>
{
    public override async Task<ASObject> HandlePacket(UpdateVisitorCenterMessageRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        player.GetWorld().SetVisitorCenterMessage(request.Message);

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class UpdateVisitorCenterMessageRequest
{
    [AmfParam(0)] public string Message { get; set; } = string.Empty;
}

public class UpdateVisitorCenterMessageRequestValidator : AbstractValidator<UpdateVisitorCenterMessageRequest>
{
    public UpdateVisitorCenterMessageRequestValidator()
    {
        RuleFor(x => x.Message).MaximumLength(150);
    }
}
