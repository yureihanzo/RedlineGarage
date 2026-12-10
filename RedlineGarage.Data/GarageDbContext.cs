// GarageDbContext.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RedlineGarage.Core.Models;
using System.Reflection.Emit;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace RedlineGarage.Data;

public class GarageDbContext : DbContext
{
    public DbSet<Motorcycle> Motorcycles => Set<Motorcycle>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<SpecEntry> SpecEntries => Set<SpecEntry>();
    public DbSet<Shop> Shops => Set<Shop>();
    public DbSet<MaintenanceLog> MaintenanceLogs => Set<MaintenanceLog>();
    public DbSet<ServiceSchedule> ServiceSchedules => Set<ServiceSchedule>();
    public DbSet<StorageLocation> StorageLocations => Set<StorageLocation>();
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<PartUsage> PartUsages => Set<PartUsage>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectTask> ProjectTasks => Set<ProjectTask>();
    public DbSet<DiagramCallout> DiagramCallouts => Set<DiagramCallout>();
    public DbSet<WebLink> WebLinks => Set<WebLink>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        options.UseSqlServer(config.GetConnectionString("Garage"));
    }

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Setting>().HasNoKey();  // simple key-value table
        mb.Entity<Motorcycle>().ToTable("Motorcycles");
    }
}