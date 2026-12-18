using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;

namespace CityVilleDotnet.Domain.Entities;

public partial class WorldObject
{
    public bool HasHeart { get; private set; }

    public void PlaceHeart()
    {
        if (HasHeart)
        {
            throw new DomainException(GameErrorType.InvalidState, $"{ItemName} already has a heart");
        }

        HasHeart = true;
    }

    public void RemoveHeart()
    {
        HasHeart = false;
    }
}
