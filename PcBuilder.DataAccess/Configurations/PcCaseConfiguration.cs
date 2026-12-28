using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.DataAccess.Configurations;

public class PcCaseConfiguration : IEntityTypeConfiguration<PcCase>
{
    public void Configure(EntityTypeBuilder<PcCase> builder)
    {
        builder.Property(c => c.SupportedFormFactors)
            .IsRequired()
            .HasMaxLength(150);
    }
}
