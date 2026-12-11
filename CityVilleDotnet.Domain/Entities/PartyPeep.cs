namespace CityVilleDotnet.Domain.Entities;

public class PartyPeep(string partyType, string itemName)
{
    public int Id { get; }
    public string PartyType { get; private set; } = partyType;
    public string ItemName { get; private set; } = itemName;
}
