using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities;

namespace PcBuilder.DataAccess.Configurations;

public class BuildItemConfiguration : IEntityTypeConfiguration<BuildItem>
{
    public void Configure(EntityTypeBuilder<BuildItem> builder)
    {
        builder.ToTable("BuildItems");

        builder.HasKey(bi => bi.Id);

        builder.Property(bi => bi.Quantity)
            .IsRequired();

        builder.Property(bi => bi.UnitPrice)
            .HasColumnType("numeric(18,2)")
            .IsRequired();

        builder.Property(bi => bi.CreatedAt)
            .IsRequired();

        builder.Property(bi => bi.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasOne(bi => bi.SystemBuild)
            .WithMany(b => b.BuildItems)
            .HasForeignKey(bi => bi.SystemBuildId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(bi => bi.HardwarePart)
            .WithMany()
            .HasForeignKey(bi => bi.HardwarePartId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(bi => bi.LineTotal);
    }
}
