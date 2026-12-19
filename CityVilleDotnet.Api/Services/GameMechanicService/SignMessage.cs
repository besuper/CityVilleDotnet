using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

public class SignMessage(CityVilleDbContext context) : AmfService<SignMessageRequest>
{
    public override async Task<ASObject> HandlePacket(SignMessageRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.ObjectId);

        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        if (gameItem.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("signMessage") is null)
        {
            throw new Exception($"No signMessage mechanic found for {obj.ItemName} in game mode {request.GameMode}");
        }

        obj.SetSignMessage(request.Params.Name);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class SignMessageRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(2)] public string GameMode { get; set; } = string.Empty;
    [AmfParam(3)] public SignMessageParamsRequest Params { get; set; } = new();
}

public class SignMessageParamsRequest
{
    [AmfParam("name")] public string Name { get; set; } = string.Empty;
}

public class SignMessageRequestValidator : AbstractValidator<SignMessageRequest>
{
    public SignMessageRequestValidator()
    {
        RuleFor(x => x.GameMode).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Params.Name).MaximumLength(10);
    }
}
