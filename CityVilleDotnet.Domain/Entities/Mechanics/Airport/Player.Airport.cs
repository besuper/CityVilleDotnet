using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public List<HelperClick> HelperClicks { get; private set; } = [];

    public void BuyTraveler(WorldObject plane, GameItem contract)
    {
        plane.AddTraveler(new Traveler());
        RemoveCash(contract.TravelerCost);
    }

    private void AddFriendTraveler(string contractName, int friendSnuid, long now)
    {
        Worlds.SelectMany(x => x.Objects).FirstOrDefault(x => x.ContractName == contractName && x.CanAddTraveler())?.AddTraveler(new Traveler(friendSnuid, now));
    }

    public void MarkHelperClicksSent()
    {
        HelperClicks.ForEach(x => x.MarkSent());
    }

    public void CollectHelperClickRewards()
    {
        var friendsCount = HelperClicks.Where(x => x.IsSent).DistinctBy(x => x.FriendSnuid).Count();

        for (var i = 0; i < friendsCount; i++)
        {
            CollectDoobersRewards("NPC_reward_parachute");
        }

        HelperClicks.RemoveAll(x => x.IsSent);
    }

    private void AddHelperClick(string contractName, int friendSnuid, long now)
    {
        HelperClicks.Add(new HelperClick(friendSnuid, contractName, now));
        
        HandleQuestsProgress("countNewHelperClicks", className: HelperClickType.VacationDestination.ToDescriptionString(), amount: 1);
    }
}
