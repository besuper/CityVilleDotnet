using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public int CorporationLevel { get; private set; }

    private int CountCorporationBusinesses(WorldObject corporation)
    {
        var corporationType = GameSettingsManager.Instance.GetItem(corporation.ItemName)?.CorporationType ?? throw new Exception($"{corporation.ItemName} is not a corporation");

        return GetWorld().CountBuildingByNames(GameSettingsManager.Instance.GetCorporationBusinessNames(corporationType));
    }

    // CorporationManager::onAddCorporation
    public void OnAddCorporation(GameItem corporationItem)
    {
        if (corporationItem.CorporationType != "Showbiz")
        {
            throw new Exception($"{corporationItem.Name} is not a showbiz corporation");
        }

        if (CorporationLevel >= corporationItem.CorporationLevel)
        {
            return;
        }

        CorporationLevel = corporationItem.CorporationLevel;

        var keepTables = CorporationLevel < 5;

        foreach (var table in GameSettingsManager.Instance.GetCorporationProfitTables("Showbiz"))
        {
            var exists = GlobalTableOverrides.Any(x => x.Keyword == table && x.Table == table && x.Source == "corporationManager");

            if (exists && !keepTables)
            {
                GlobalTableOverrides.RemoveAll(x => x.Keyword == table && x.Table == table && x.Source == "corporationManager");
            }
            else if (!exists && keepTables)
            {
                GlobalTableOverrides.Add(new GlobalTableOverride(table, table, "corporationManager"));
            }
        }
    }
}
