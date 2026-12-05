using CmdScale.EntityFrameworkCore.TimescaleDB.Configuration.Hypertable;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Npgsql.EntityFrameworkCore.PostgreSQL.ValueGeneration;

namespace Loris.Models.Configurations;

public class AutomationLogEntityConfiguration : IEntityTypeConfiguration<AutomationLog>
{
    public void Configure(EntityTypeBuilder<AutomationLog> builder)
    {
        builder.HasKey(e => new { e.Id, e.Time });
        builder.Property(e => e.Id).HasValueGenerator<NpgsqlSequentialGuidValueGenerator>();

        builder.ComplexCollection(e => e.MetConditions, d => d.ToJson());
        builder.Property(e => e.Trigger).HasColumnType("jsonb");
        builder.Property(e => e.Action).HasColumnType("jsonb");

        builder
            .IsHypertable(e => e.Time)
            .WithChunkTimeInterval("7 days")
            .EnableCompression()
            .WithCompressionOrderBy(OrderByBuilder.For<AutomationLog>(e => e.Time).Descending())
            .WithCompressChunkTimeInterval("30 days");
    }
}
