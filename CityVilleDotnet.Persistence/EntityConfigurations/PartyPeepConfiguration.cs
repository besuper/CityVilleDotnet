using CityVilleDotnet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityVilleDotnet.Persistence.EntityConfigurations;

public class PartyPeepConfiguration : IEntityTypeConfiguration<PartyPeep>
{
    public void Configure(EntityTypeBuilder<PartyPeep> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.PartyType).HasMaxLength(64);
        builder.Property(x => x.ItemName).HasMaxLength(64);
    }
}
