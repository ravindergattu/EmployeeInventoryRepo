using Inventory.Application;using Inventory.Domain;using Microsoft.EntityFrameworkCore;
namespace Inventory.Infrastructure;
public class InventoryDb(DbContextOptions<InventoryDb> options):DbContext(options),IInventoryDb {
 public DbSet<Employee> Employees=>Set<Employee>();public DbSet<Asset> Assets=>Set<Asset>();public DbSet<Allocation> Allocations=>Set<Allocation>();
 protected override void OnModelCreating(ModelBuilder b){b.Entity<Employee>().Property(x=>x.Email).HasMaxLength(256);b.Entity<Employee>().Property(x=>x.AddressLine1).HasMaxLength(500);b.Entity<Employee>().Property(x=>x.Phone).HasMaxLength(15);b.Entity<Employee>().HasIndex(x=>x.Email).IsUnique();b.Entity<Asset>().Property(x=>x.Tag).HasMaxLength(100);b.Entity<Asset>().HasIndex(x=>x.Tag).IsUnique();b.Entity<Asset>().Property(x=>x.Version).IsRowVersion();b.Entity<Allocation>().HasIndex(x=>x.AssetId).IsUnique().HasFilter("[ReturnedAt] IS NULL");b.Entity<Allocation>().HasOne<Asset>().WithMany().HasForeignKey(x=>x.AssetId).OnDelete(DeleteBehavior.Restrict);b.Entity<Allocation>().HasOne<Employee>().WithMany().HasForeignKey(x=>x.EmployeeId).OnDelete(DeleteBehavior.Restrict);}
}
