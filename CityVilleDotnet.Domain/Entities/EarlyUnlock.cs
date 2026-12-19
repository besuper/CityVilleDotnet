namespace CityVilleDotnet.Domain.Entities;

public class EarlyUnlock
{
    public int Id { get; set; }
    public string Name { get; set; }

    public EarlyUnlock(string name)
    {
        Name = name;
    }
}
