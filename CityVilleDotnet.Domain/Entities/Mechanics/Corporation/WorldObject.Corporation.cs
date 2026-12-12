namespace CityVilleDotnet.Domain.Entities;

public partial class WorldObject
{
    public int? BoughtBusinessCount { get; private set; }

    public void CompleteCorpBusinessCount(int amount, int businessCount)
    {
        if ((BoughtBusinessCount ?? 0) + businessCount < amount)
        {
            BoughtBusinessCount = amount - businessCount;
        }
    }
}
