using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public void GiveSkyscraperCoupon(WorldObject obj)
    {
        var couponName = GetSkyscraperCoupon(obj);

        if (couponName is not null)
        {
            GiveCoupon(couponName, obj.WorldFlatId);
        }
    }

    public void ReassociateSkyscraperCoupon(World world, WorldObject obj)
    {
        var couponName = GetSkyscraperCoupon(obj);

        var coupon = Coupons.FirstOrDefault(x => x.Name == couponName && x.WorldFlatId is not null && world.Objects.All(o => o.WorldFlatId != x.WorldFlatId));

        if (coupon is not null)
        {
            coupon.WorldFlatId = obj.WorldFlatId;
        }
    }

    private static string? GetSkyscraperCoupon(WorldObject obj)
    {
        var item = GameSettingsManager.Instance.GetItem(obj.ItemName);

        return obj.ClassName == BuildingClassType.Skyscraper && item?.Level == 6 ? item.HarvestLoopConfig?.RequiredCoupon : null;
    }
}
