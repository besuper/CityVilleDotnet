using CityVilleDotnet.Api.Common.Amf;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Persistence;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Api.Services.WorldService;

public class SendToStorage(CityVilleDbContext context) : AmfService<SendToStorageRequest>
{
    public override async Task<ASObject> HandlePacket(SendToStorageRequest request, Guid playerId, CancellationToken cancellationToken)
    {
        if (request.Storage.Length == 0)
        {
            throw new Exception("Invalid storage request");
        }
        
        var player = await context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects)
            .ThenInclude(x => x.MechanicCounters)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects)
            .ThenInclude(x => x.Slots)
            .Include(x => x.Worlds.Where(w => w.Type == w.Player!.LastPlayedWorldType))
            .ThenInclude(x => x!.Objects)
            .ThenInclude(x => x.CustomerSources)
            .Include(x => x.InventoryItems)
            .ThenInclude(x => x.StoredObject)
            .Include(x => x.HotelGuests.Where(g => g.HotelId == request.Building.Id))
            .Include(x => x.Quests.Where(q => q.QuestType == QuestType.Active))
            .FirstOrDefaultAsync(x => x.Id == playerId, cancellationToken) ?? throw new Exception("Player not found");
        
        var world = player.GetWorld();
        var obj = world.GetBuildingByClientId(request.Building.Id);

        var storageRequest = request.Storage[0];
        var isStackable = obj.GetClassName().IsStackable();

        obj.PrepareForStorage(player.Level);
        player.AddItem(obj.GetBuildingItemName(), 1, storageRequest.Key, isStackable ? null : obj);

        world.RemoveBuilding(obj);

        if (obj.HasHotelGuests())
        {
            player.CheckOutHotel(world.Type, obj);
        }

        if (isStackable)
        {
            context.Remove(obj);
        }
        
        player.HandleQuestsProgress("storeItemByClass", className: storageRequest.Key);

        switch (storageRequest.Origin)
        {
            case "store":
                player.HandleQuestsProgress("countStoreItem", itemName: obj.GetItemName());
                break;
            case "move":
                player.HandleQuestsProgress("countMoveToStorage", itemName: obj.GetItemName());
                break;
        }

        world.CalculatePopulation();

        await context.SaveChangesAsync(cancellationToken);

        return new CityVilleResponse();
    }
}

public class SendToStorageRequest
{
    [AmfParam(1)] public BuildingSendToStorageRequest Building { get; set; } = new();
    [AmfParam(3)] public StorageDetails[] Storage { get; set; } = [];
}

public class BuildingSendToStorageRequest
{
    [AmfParam("id")] public int Id { get; set; }
}