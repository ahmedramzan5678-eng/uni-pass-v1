using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UniPass.Api.Domain;

namespace UniPass.Api.Data;

internal sealed class AuditConfiguration : IEntityTypeConfiguration<AuditEvent>
{
    public void Configure(EntityTypeBuilder<AuditEvent> events)
    {
        events.Property(x => x.Action).HasConversion<string>().HasMaxLength(48);
        events.Property(x => x.TargetType).HasMaxLength(48);
        events.Property(x => x.TargetId).HasMaxLength(80);
        events.Property(x => x.CorrelationId).HasMaxLength(80);
        events.HasIndex(x => new { x.TargetType, x.TargetId, x.OccurredUtc });
        events.HasIndex(x => new { x.ActorId, x.OccurredUtc });
    }
}
