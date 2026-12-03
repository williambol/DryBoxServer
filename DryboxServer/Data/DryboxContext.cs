using Microsoft.EntityFrameworkCore;

namespace DryboxServer.Data;

public class DryboxContext(DbContextOptions<DryboxContext> options) : DbContext(options)
{
    public DbSet<Device> Devices { get; set; }
    
    public DbSet<Reading> Readings { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DryboxContext).Assembly);
    }
}