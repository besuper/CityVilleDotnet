using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public InventoryItem? UseCrewBonus(WorldObject building, GameItem buildingItem, string gateName)
    {
        var gate = buildingItem.GetGates().FirstOrDefault(x => x.Name == gateName && x.Type == "crew");
        var requiredCrew = gate?.Keys.FirstOrDefault(x => x?.Name == "required_crew")?.Amount ?? 0;
        var missingCrew = requiredCrew - building.CrewMembers.Count;

        if (missingCrew <= 0 || CountInventoryItem("crew_bonus") < missingCrew)
        {
            return null;
        }

        for (var i = 0; i < missingCrew; i++)
        {
            building.AddCrewMember(null);
        }

        return RemoveItem("crew_bonus", missingCrew);
    }
}
