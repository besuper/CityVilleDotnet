using CityVilleDotnet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityVilleDotnet.Persistence.EntityConfigurations;

public class HotelGuestConfiguration : IEntityTypeConfiguration<HotelGuest>
{
    public void Configure(EntityTypeBuilder<HotelGuest> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.Message).HasMaxLength(256);
    }
}
