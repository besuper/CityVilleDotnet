using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public void DispatchHelicopter(World world, WorldObject heliport, GameItem heliportItem, GameItem contract, List<int> targetIds, long actionTime)
    {
        var buildingCount = contract.HelicopterBuildingCount ?? 0;

        if (targetIds.Count == 0 || targetIds.Count > buildingCount || (contract.HelicopterType == "tourist" && targetIds.Count != buildingCount))
        {
            throw new Exception($"Invalid target count {targetIds.Count} for {contract.Name}");
        }

        if (heliport.HasGrown())
        {
            heliport.Plow();
        }

        PlantMechanicContract(heliport, heliportItem, contract);
        HandleQuestsProgress("dispatchHelicopter");

        foreach (var target in targetIds.Select(world.GetBuildingByClientId))
        {
            if (contract.HelicopterType == "harvest")
            {
                if (!target.CanHarvest())
                {
                    throw new Exception($"Building {target.WorldFlatId} is not harvestable (state {target.State})");
                }

                var itemName = target.GetItemName();
                var contractName = target.ContractName;

                HarvestObject(world, target, actionTime);
                TrackHarvestProgress(target, itemName, contractName);
            }

            if (contract.HelicopterType == "supply")
            {
                target.OpenBusiness(Level);

                HandleQuestsProgress("openBusinessByClass", className: target.GetClassName().ToString());
                HandleQuestsProgress("openBusinessByName", itemName: target.GetItemName());
                HandleQuestsProgress("openBusinessByKeyword", itemName: target.GetItemName());
                HandleQuestsProgress("countSupplyItemByName", itemName: target.GetItemName());
            }

            if (contract.HelicopterType == "tourist")
            {
                var maxVisits = GameSettingsManager.Instance.GetItem(target.ItemName)?.CommodityRequired ?? 0;

                if (!target.UpdateVisits(maxVisits - (target.Visits ?? 0)))
                {
                    throw new Exception($"Can't send tourists to {target.WorldFlatId} (state {target.State})");
                }
            }
        }
    }
}
