using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public partial class WorldObject
{
    public List<WorldObjectCustomerSource> CustomerSources { get; private set; } = [];

    public bool IsHotel()
    {
        return ClassName == BuildingClassType.Hotel;
    }

    public bool HasHotelGuests()
    {
        return ClassName is BuildingClassType.Hotel or BuildingClassType.SocialBusiness;
    }

    public bool IsOpenForGuests()
    {
        return State == WorldObjectState.Open || (ClassName == BuildingClassType.SocialBusiness && State == WorldObjectState.ClosedHarvestable);
    }

    public void AddCustomerSource(string source, int count)
    {
        var customerSource = CustomerSources.FirstOrDefault(x => x.Source == source);

        if (customerSource is null)
        {
            customerSource = new WorldObjectCustomerSource(source);
            CustomerSources.Add(customerSource);
        }

        customerSource.Add(count);
    }

    public void TrackCustomerSources(IReadOnlyDictionary<string, int> npcBreakDown)
    {
        var gameItem = GameSettingsManager.Instance.GetItem(ItemName);

        if (gameItem?.TracksCustomerSources() != true)
        {
            return;
        }

        var farming = GameSettingsManager.Instance.GetSettings();

        foreach (var (source, count) in npcBreakDown)
        {
            AddCustomerSource(source, count * farming.GetNpcMultiplier(source, gameItem.Type));
        }
    }

    public void ClearCustomerSources()
    {
        CustomerSources.Clear();
    }
}