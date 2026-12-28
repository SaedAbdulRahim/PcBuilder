using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.DataAccess.Configurations;

public class HardwarePartConfiguration : IEntityTypeConfiguration<HardwarePart>
{
    public void Configure(EntityTypeBuilder<HardwarePart> builder)
    {
        builder.ToTable("HardwareParts");

        builder.HasKey(p => p.Id);

        builder.HasDiscriminator<string>("PartType")
            .HasValue<Cpu>("Cpu")
            .HasValue<Gpu>("Gpu")
            .HasValue<Motherboard>("Motherboard")
            .HasValue<Ram>("Ram")
            .HasValue<Storage>("Storage")
            .HasValue<PowerSupply>("PowerSupply")
            .HasValue<PcCase>("PcCase");

        builder.Property("PartType")
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.Brand)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.Price)
            .HasColumnType("numeric(18,2)")
            .IsRequired();

        builder.Property(p => p.StockQuantity)
            .IsRequired();

        builder.Property(p => p.Category)
            .IsRequired();

        builder.Property(p => p.CreatedAt)
            .IsRequired();

        builder.Property(p => p.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasIndex(p => new { p.Brand, p.Name })
            .IsUnique();

        builder.HasIndex(p => p.Category);

        builder.Ignore(p => p.SpecSummary);
    }
}
