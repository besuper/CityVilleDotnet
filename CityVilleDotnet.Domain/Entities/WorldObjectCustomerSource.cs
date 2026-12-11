namespace CityVilleDotnet.Domain.Entities;

public class WorldObjectCustomerSource
{
    public int Id { get; set; }
    public string Source { get; private set; } = string.Empty;
    public int Count { get; private set; }

    private WorldObjectCustomerSource()
    {
    }

    public WorldObjectCustomerSource(string source)
    {
        Source = source;
    }

    public void Add(int amount)
    {
        Count += amount;
    }
}
