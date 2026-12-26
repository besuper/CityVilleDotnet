using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public void SpendOnMechanicGate(WorldObject obj, GameItem item, string data, int amount)
    {
        var gate = item.GetMechanicGate(data) ?? throw new Exception($"No {data} mechanic gate on {item.Name}");
        var key = gate.GetSingleKey();
        var spent = obj.GetMechanicCounter(data);

        if (amount > key.Amount - spent)
        {
            throw new DomainException(GameErrorType.ForceReload, $"Can't spend {amount} {key.Name} on {item.Name}: {spent}/{key.Amount}");
        }

        switch (key.Name)
        {
            case "energy":
                RemoveEnergy(amount);
                AddXp(amount);
                break;
            case "gold":
                RemoveCoins(amount);
                break;
            case "goods":
                RemoveGoods(amount);
                break;
            default:
                throw new Exception($"Resource {key.Name} of {item.Name} is not supported");
        }

        obj.SetMechanicCounter(data, spent + amount);
    }

    public void BuyMechanicGate(WorldObject obj, GatesItem gate)
    {
        var data = gate.Data ?? throw new Exception($"Gate {gate.Name} of {obj.ItemName} has no mechanic data");
        var required = gate.GetSingleKey().Amount;
        var remaining = required - obj.GetMechanicCounter(data);

        if (remaining <= 0)
        {
            return;
        }

        var progress = 1 - (double)remaining / required;

        RemoveCash(Math.Max((int)Math.Floor((1 - progress) * gate.CashCost), 1));
        obj.SetMechanicCounter(data, required);
    }
}
