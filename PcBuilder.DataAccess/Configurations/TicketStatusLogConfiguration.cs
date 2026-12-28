using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities;

namespace PcBuilder.DataAccess.Configurations;

public class TicketStatusLogConfiguration : IEntityTypeConfiguration<TicketStatusLog>
{
    public void Configure(EntityTypeBuilder<TicketStatusLog> builder)
    {
        builder.ToTable("TicketStatusLogs");

        builder.HasKey(log => log.Id);

        builder.Property(log => log.OldStatus)
            .IsRequired();

        builder.Property(log => log.NewStatus)
            .IsRequired();

        builder.Property(log => log.ChangedAt)
            .IsRequired();

        builder.Property(log => log.Note)
            .HasMaxLength(500);

        builder.Property(log => log.CreatedAt)
            .IsRequired();

        builder.Property(log => log.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasIndex(log => new { log.RepairTicketId, log.ChangedAt });

        builder.HasOne(log => log.RepairTicket)
            .WithMany(t => t.StatusLogs)
            .HasForeignKey(log => log.RepairTicketId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
