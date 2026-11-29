using FailSafeWeatherMonitor.Models;
using Microsoft.EntityFrameworkCore;

namespace FailSafeWeatherMonitor.Data;

public class WeatherDbContext : DbContext
{
    public WeatherDbContext(DbContextOptions<WeatherDbContext> options) : base(options) { }

    public DbSet<WeatherDataPoint> WeatherDataPoints => Set<WeatherDataPoint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WeatherDataPoint>(entity =>
        {
            entity.Property(x => x.StationName).HasMaxLength(100).IsRequired();
            entity.Property(x => x.DataSource).HasMaxLength(20).IsRequired();
            entity.HasIndex(x => new { x.StationName, x.Timestamp }).IsUnique();
        });
    }
}
