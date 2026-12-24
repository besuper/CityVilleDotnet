using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public void SpendBuildEnergy(WorldObject obj, GameItem targetItem, int amount)
    {
        var gate = targetItem.GetGates().FirstOrDefault(x => x.Type == "mechanic" && x.Data == "build") ?? throw new Exception($"No build energy gate on {targetItem.Name}");
        
        var required = gate.Keys.OfType<GateKey>().Where(x => x.Name == "energy").Sum(x => x.Amount);
        var spent = obj.GetMechanicCounter("build");

        if (amount > required - spent)
        {
            throw new DomainException(GameErrorType.ForceReload, $"Can't spend {amount} energy on {targetItem.Name}: {spent}/{required}");
        }

        RemoveEnergy(amount);
        AddXp(amount);
        obj.SetMechanicCounter("build", spent + amount);
    }

    public void BuyBuildGate(WorldObject obj, GatesItem gate)
    {
        var required = gate.Keys.OfType<GateKey>().Sum(x => x.Amount);
        var remaining = required - obj.GetMechanicCounter("build");

        if (remaining <= 0)
        {
            return;
        }

        var progress = 1 - (double)remaining / required;

        RemoveCash(Math.Max((int)Math.Floor((1 - progress) * gate.CashCost), 1));
        obj.SetMechanicCounter("build", required);
    }
}
