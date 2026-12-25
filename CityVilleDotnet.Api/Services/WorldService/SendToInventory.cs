using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

internal sealed class SendToInventory(CityVilleDbContext context) : AmfService<SendToInventoryRequest>
{
    public override async Task<ASObject> HandlePacket(SendToInventoryRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects)
            .ThenInclude(x => x.FranchiseLocation)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects)
            .ThenInclude(x => x.StorageItems)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects)
            .ThenInclude(x => x.Slots)
            .Include(x => x.InventoryItems)
            .Include(x => x.HotelGuests.Where(g => g.HotelId == request.Building.Id))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");
        
        var world = player.GetWorld();
        var obj = world.GetBuildingByClientId(request.Building.Id);

        var itemName = obj.GetBuildingItemName();
        var gameItem = GameSettingsManager.Instance.GetItem(itemName) ?? throw new Exception($"Can't find game item for {itemName}");

        if (gameItem.SellSendsToInventory is null)
        {
            throw new Exception("SellSendsToInventory is null");
        }

        if (bool.TryParse(gameItem.SellSendsToInventory, out var result) && !result)
        {
            throw new Exception("SellSendsToInventory is disabled");
        }

        player.AddItem(itemName);

        world.RemoveBuilding(obj);

        if (obj.HasHotelGuests())
        {
            player.CheckOutHotel(world.Type, obj);
        }
        context.Set<WorldObject>().Remove(obj);

        world.CalculatePopulation();

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class SendToInventoryRequest
{
    [AmfParam(1)] public BuildingSendToInventoryRequest Building { get; set; } = new();
}

public class BuildingSendToInventoryRequest
{
    [AmfParam("id")] public int Id { get; set; }
}