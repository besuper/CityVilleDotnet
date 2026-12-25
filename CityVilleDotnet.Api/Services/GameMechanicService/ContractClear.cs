using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Features.Gateway.Endpoint;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluentValidation;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.GameMechanicService;

public class ContractClear(CityVilleDbContext context) : AmfService<ContractClearRequest>
{
    public override async Task<ASObject> HandlePacket(ContractClearRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x.Objects.Where(o => o.WorldFlatId == request.ObjectId || o.TempId == request.ObjectId))
            .ThenInclude(x => x.Workers)
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");

        var obj = player.GetWorld().GetBuildingByClientId(request.ObjectId);

        var gameItem = GameSettingsManager.Instance.GetItem(obj.ItemName) ?? throw new Exception($"Can't find game item for {obj.ItemName}");

        var mechanic = gameItem.Mechanics?.GetMechanicByGameMode(request.GameMode)?.GetMechanicItemByType("contractClear")
                       ?? throw new Exception($"No contractClear mechanic found for {obj.ItemName} in game mode {request.GameMode}");

        if (obj.ContractName is null || !obj.IsWithered())
        {
            return new CityVilleResponse().Error(GameErrorType.ForceReload).ErrorMessage($"Contract is not withered! {obj.WorldFlatId} {obj.ItemName} {obj.ContractName}");
        }

        var contract = GameSettingsManager.Instance.GetItem(obj.ContractName) ?? throw new Exception($"Can't find contract {obj.ContractName}");

        player.ClearMechanicContract(obj, contract, mechanic);

        await context.SaveChangesAsync(cancellationToken);

        return GatewayService.CreateEmptyResponse();
    }
}

public class ContractClearRequest
{
    [AmfParam(0)] public int ObjectId { get; set; }
    [AmfParam(2)] public string GameMode { get; set; } = string.Empty;
}

public class ContractClearRequestValidator : AbstractValidator<ContractClearRequest>
{
    public ContractClearRequestValidator()
    {
        RuleFor(x => x.GameMode).NotEmpty().MaximumLength(64);
    }
}
