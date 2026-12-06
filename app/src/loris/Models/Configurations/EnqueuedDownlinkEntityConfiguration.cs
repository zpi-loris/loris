using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Loris.Models.Configurations;

public class EnqueuedDownlinkEntityConfiguration : IEntityTypeConfiguration<EnqueuedDownlink>
{
    public void Configure(EntityTypeBuilder<EnqueuedDownlink> builder)
    {
        // primary key
        builder.HasKey(e => e.QueueItemId);
        builder.Property(e => e.QueueItemId).ValueGeneratedNever();

        builder.Property(e => e.Downlink).HasColumnType("jsonb");
    }
}
