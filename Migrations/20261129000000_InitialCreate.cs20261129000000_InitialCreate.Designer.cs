using System;
using FailSafeWeatherMonitor.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace FailSafeWeatherMonitor.Migrations;

[DbContext(typeof(WeatherDbContext))]
[Migration("20261129000000_InitialCreate")]
partial class InitialCreate
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "8.0.11");
        modelBuilder.Entity("FailSafeWeatherMonitor.Models.WeatherDataPoint", b =>
        {
            b.Property<int>("Id").ValueGeneratedOnAdd().HasColumnType("int")
                .HasAnnotation("SqlServer:ValueGenerationStrategy", SqlServerValueGenerationStrategy.IdentityColumn);
            b.Property<string>("DataSource").IsRequired().HasMaxLength(20).HasColumnType("nvarchar(20)");
            b.Property<double>("Humidity").HasColumnType("float");
            b.Property<string>("StationName").IsRequired().HasMaxLength(100).HasColumnType("nvarchar(100)");
            b.Property<double>("Temperature").HasColumnType("float");
            b.Property<DateTime>("Timestamp").HasColumnType("datetime2");
            b.HasKey("Id");
            b.HasIndex("StationName", "Timestamp").IsUnique();
            b.ToTable("WeatherDataPoints");
        });
    }
}
