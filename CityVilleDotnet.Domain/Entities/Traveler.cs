namespace CityVilleDotnet.Domain.Entities;

public class Traveler
{
    public int Id { get; private set; }
    public int? FriendSnuid { get; private set; }
    public long? HelpedAt { get; private set; }

    public Traveler()
    {
    }

    public Traveler(int friendSnuid, long helpedAt)
    {
        FriendSnuid = friendSnuid;
        HelpedAt = helpedAt;
    }
}
