using Microsoft.EntityFrameworkCore;
using Zheludov_map.Domain.Entities;

namespace Zheludov_map.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Node> Nodes => Set<Node>();
    public DbSet<Connection> Connections => Set<Connection>();

    public DbSet<RouteQuery> RouteQueries => Set<RouteQuery>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Building>()
            .HasMany(b => b.Rooms)
            .WithOne(r => r.Building!)
            .HasForeignKey(r => r.BuildingId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Node>()
            .HasOne(n => n.Building)
            .WithMany()
            .HasForeignKey(n => n.BuildingId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Room>()
            .HasOne(r => r.EntranceNode)
            .WithMany()
            .HasForeignKey(r => r.EntranceNodeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Connection>()
            .HasOne(c => c.FromNode)
            .WithMany()
            .HasForeignKey(c => c.FromNodeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Connection>()
            .HasOne(c => c.ToNode)
            .WithMany()
            .HasForeignKey(c => c.ToNodeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<RouteQuery>()
            .Property(x => x.FromCode)
            .HasMaxLength(32)
            .IsRequired();

        modelBuilder.Entity<RouteQuery>()
            .Property(x => x.ToCode)
            .HasMaxLength(32)
            .IsRequired();

        modelBuilder.Entity<RouteQuery>()
            .Property(x => x.ErrorMessage)
            .HasMaxLength(500);

        modelBuilder.Entity<RouteQuery>()
            .HasIndex(x => x.RequestedAtUtc);
    }
}
