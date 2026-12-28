using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.DataAccess.Configurations;

public class PowerSupplyConfiguration : IEntityTypeConfiguration<PowerSupply>
{
    public void Configure(EntityTypeBuilder<PowerSupply> builder)
    {
        builder.Property(p => p.Wattage)
            .IsRequired();

        builder.Property(p => p.EfficiencyRating)
            .IsRequired()
            .HasMaxLength(50);
    }
}
