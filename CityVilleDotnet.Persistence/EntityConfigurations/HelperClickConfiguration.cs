using CityVilleDotnet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityVilleDotnet.Persistence.EntityConfigurations;

public class HelperClickConfiguration : IEntityTypeConfiguration<HelperClick>
{
    public void Configure(EntityTypeBuilder<HelperClick> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.FriendSnuid);
        builder.Property(x => x.ContractName).HasMaxLength(64);
        builder.Property(x => x.ClickedAt);
        builder.Property(x => x.IsSent);
    }
}
