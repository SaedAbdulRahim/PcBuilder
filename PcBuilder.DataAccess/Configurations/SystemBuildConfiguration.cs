using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities;

namespace PcBuilder.DataAccess.Configurations;

public class SystemBuildConfiguration : IEntityTypeConfiguration<SystemBuild>
{
    public void Configure(EntityTypeBuilder<SystemBuild> builder)
    {
        builder.ToTable("SystemBuilds");

        builder.HasKey(b => b.Id);

        builder.Property(b => b.BuildName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(b => b.TotalPrice)
            .HasColumnType("numeric(18,2)")
            .IsRequired();

        builder.Property(b => b.Notes)
            .HasMaxLength(1000);

        builder.Property(b => b.IsAiGenerated)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(b => b.CreatedAt)
            .IsRequired();

        builder.Property(b => b.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasOne(b => b.Customer)
            .WithMany(c => c.SystemBuilds)
            .HasForeignKey(b => b.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
