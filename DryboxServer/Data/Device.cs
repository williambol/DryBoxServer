using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DryboxServer.Data;

public class Device
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public List<Reading> Readings { get; set; } = [];
}

public class DeviceConfiguration : IEntityTypeConfiguration<Device>
{
    public void Configure(EntityTypeBuilder<Device> builder)
    {
        builder.HasKey(x => x.Id);
        
        builder.Property(x => x.Name).HasMaxLength(128).IsRequired();
        
        builder.HasIndex(x => x.Name).IsUnique();
    }
}