using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Helpdesk.Infrastructure.Persistence.Configurations;

public sealed class SlaSettingConfiguration : IEntityTypeConfiguration<SlaSetting>
{
    public void Configure(EntityTypeBuilder<SlaSetting> builder)
    {
        builder.ToTable("sla_settings");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Priority)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(x => x.FirstResponseTargetMinutes)
            .IsRequired();

        builder.Property(x => x.ResolutionTargetMinutes)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        builder.HasIndex(x => x.Priority)
            .IsUnique();

        var seededAt = new DateTimeOffset(2026, 3, 13, 0, 0, 0, TimeSpan.Zero);

        builder.HasData(
            new SlaSetting
            {
                Id = Guid.Parse("39fa7fcc-8b6d-4608-b53b-047f28524720"),
                Priority = TicketPriority.Low,
                FirstResponseTargetMinutes = 480,
                ResolutionTargetMinutes = 4320,
                UpdatedAt = seededAt
            },
            new SlaSetting
            {
                Id = Guid.Parse("f4f92eb8-cf2f-44de-9449-2f6f95b1f949"),
                Priority = TicketPriority.Medium,
                FirstResponseTargetMinutes = 240,
                ResolutionTargetMinutes = 2880,
                UpdatedAt = seededAt
            },
            new SlaSetting
            {
                Id = Guid.Parse("12b8a9ce-8ab2-41ac-bf79-95f0d8eb2f5a"),
                Priority = TicketPriority.High,
                FirstResponseTargetMinutes = 60,
                ResolutionTargetMinutes = 1440,
                UpdatedAt = seededAt
            },
            new SlaSetting
            {
                Id = Guid.Parse("76f595e2-e019-4f4e-9d4f-a8a3d9abf5d0"),
                Priority = TicketPriority.Critical,
                FirstResponseTargetMinutes = 15,
                ResolutionTargetMinutes = 240,
                UpdatedAt = seededAt
            });
    }
}
