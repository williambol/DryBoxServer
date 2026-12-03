using CmdScale.EntityFrameworkCore.TimescaleDB.Configuration.Hypertable;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DryboxServer.Data;

public class Reading
{
    public Guid DeviceId { get; set; }
    
    public virtual Device? Device { get; set; }
    
    public DateTimeOffset Timestamp { get; set; }
    
    public decimal Temperature { get; set; }
    
    public decimal Humidity { get; set; }
    
    public decimal BatteryVoltage { get; set; }
}

public class ReadingConfiguration : IEntityTypeConfiguration<Reading>
{
    public void Configure(EntityTypeBuilder<Reading> builder)
    {
        builder.HasKey(x => new {x.DeviceId, x.Timestamp});

        builder.IsHypertable(r => r.Timestamp).WithChunkTimeInterval("7 days");
    }
}