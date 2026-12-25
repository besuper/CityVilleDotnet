using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    // road -> road-2
    public InventoryItem? FindStoredItem(string itemName, int? clientId = null)
    {
        var storageItemName = GetStorageItemName(itemName);

        var storedItems = InventoryItems.Where(x => x.StorageType is not null && x.Name == itemName).OrderByDescending(x => x.Id).ToList();

        return storedItems.FirstOrDefault(x => x.StoredObject?.TempId == clientId)
               ?? storedItems.FirstOrDefault(x => x.StoredObject?.WorldFlatId == clientId)
               ?? storedItems.FirstOrDefault()
               ?? InventoryItems.FirstOrDefault(x => x.StorageType is not null && x.Name == storageItemName);
    }

    public InventoryItem? RemoveStoredItem(InventoryItem item)
    {
        item.RemoveAmount(1);

        if (item.Amount > 0)
        {
            return null;
        }

        InventoryItems.Remove(item);

        return item;
    }

    // BaseStorageUnit::add avoid storing road-2 -4 ...
    private static string GetStorageItemName(string itemName)
    {
        return GameSettingsManager.Instance.GetItem(itemName)?.Type == "road" ? "road" : itemName;
    }

    public int GetDecoStorageCapacity()
    {
        return InventoryItems
            .Where(x => x.StorageType is null)
            .Select(x => GameSettingsManager.Instance.GetItem(x.Name)?.GetCapacitySetQuantity() ?? 0)
            .Append(50) // Initial max capacity
            .Max();
    }

    // StorageSupplyMechanic::updatePlayerCommodities + awardUpgradeActions
    public void SupplyStorage(IReadOnlyCollection<WorldObject> storedObjects)
    {
        var commodities = WorldObject.GetStorageSupplyCommodities(storedObjects);

        if (commodities.Count == 0) throw new DomainException(GameErrorType.InvalidState);
        if (commodities.Any(x => GetGoodsByType(x.Type) < x.Amount)) throw new DomainException(GameErrorType.NotEnoughMoney);

        foreach (var (type, amount) in commodities)
        {
            RemoveGoodByType(type, amount);
        }

        foreach (var stored in storedObjects)
        {
            stored.CountBusinessUpgradeAction(GameSettingsManager.Instance.GetItem(stored.ItemName), Level);
        }
    }

    // MallHarvestMechanic::preHarvest + StorageStateHarvestMechanic::processHarvest
    public void CollectStorageSupplyRewards(GameItem containerItem, IReadOnlyCollection<string> resourceNames)
    {
        var resources = resourceNames
            .Select(x => GameSettingsManager.Instance.GetItem(x))
            .OfType<GameItem>()
            .ToList();

        var harvestMechanic = containerItem.GetGameEventMechanic("harvestState");
        var mysteryBusinessReq = harvestMechanic?.MysteryBusinessReq ?? 0;

        if (mysteryBusinessReq > 0)
        {
            var modifierGroup = resources.Count >= mysteryBusinessReq ? containerItem.Name : harvestMechanic!.PreviousState;

            if (modifierGroup is not null)
            {
                CollectDoobersRewards(containerItem.Name, modifierGroup);
            }
        }

        // CustomerStorageStateHarvestMechanic::applyPayoutMultipliers
        var bonusPercent = 100 + GameSettingsManager.Instance.GetCommodityBonus(containerItem.GetDefaultCommodityName());

        foreach (var resource in resources)
        {
            var customers = resource.CustomerCapacity > 0 ? resource.CustomerCapacity.Value : resource.CommodityRequired ?? 0;

            CollectDoobersRewards(resource.Name, coinMultiplier: customers * bonusPercent / 100.0);
        }
    }

    // StorageStateHarvestMechanic::processHarvest
    public void CollectStoredObjectsRewards(GameItem containerItem, List<WorldObject> harvestedObjects)
    {
        var itemNames = harvestedObjects.Select(x => x.ItemName).ToList();

        if (containerItem.GetGameEventMechanic("harvestState")?.CountSelf == true)
        {
            itemNames.Add(containerItem.Name);
        }

        var coinMultiplier = 1 + (containerItem.HarvestBonuses?.Bonuses.Where(x => x.Name == "slottedContainerBonus" && x.Field == "coinYield").Sum(x => x.PercentModifier) ?? 0) / 100;

        foreach (var itemName in itemNames)
        {
            CollectDoobersRewards(itemName, coinMultiplier: coinMultiplier);
        }
    }
}
