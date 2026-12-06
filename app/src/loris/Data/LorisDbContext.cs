using CmdScale.EntityFrameworkCore.TimescaleDB;
using Loris.Models;
using Loris.Protocol;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Loris.Data;

public partial class LorisDbContext : IdentityDbContext<User, UserRole, Guid>
{
    public LorisDbContext() { }

    public LorisDbContext(DbContextOptions<LorisDbContext> options)
        : base(options) { }

    public virtual DbSet<Device> Devices { get; set; }

    public virtual DbSet<Models.Function> Functions { get; set; }

    public virtual DbSet<Models.Sensor> Sensors { get; set; }

    public virtual DbSet<SensorReading> SensorReadings { get; set; }

    public virtual DbSet<Automation> Automations { get; set; }

    public virtual DbSet<AutomationLog> AutomationLogs { get; set; }

    public virtual DbSet<EnqueuedDownlink> EnqueuedDownlinks { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
        optionsBuilder
            .UseNpgsql(options =>
                options
                    .MapEnum<DeviceStatus>()
                    .MapEnum<SensorValueType>()
                    .MapEnum<SensorSemantics>()
                    .MapEnum<FuncArgType>()
                    .MapEnum<Role>()
            )
            .UseSnakeCaseNamingConvention()
            .UseTimescaleDb();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LorisDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DevEui>().HaveConversion<DevEui.ValueConverter>();
    }
}
