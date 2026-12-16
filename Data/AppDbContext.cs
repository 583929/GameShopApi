using GameShopApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameShopApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Player> Players => Set<Player>();

    public DbSet<Item> Items => Set<Item>();

    public DbSet<Inventory> Inventories => Set<Inventory>();

    public DbSet<Purchase> Purchases => Set<Purchase>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Tên bảng, tên cột đúng sơ đồ Phần II (bảng số ít: Player, Item, Inventory, Purchase).
        modelBuilder.Entity<Player>(entity =>
        {
            entity.ToTable("Player");
            entity.HasKey(player => player.PlayerId);
            entity.Property(player => player.Username).HasMaxLength(20).IsRequired();
            entity.HasIndex(player => player.Username).IsUnique();
            entity.Property(player => player.DisplayName).HasMaxLength(50).IsRequired();
            entity.Property(player => player.PasswordHash).HasMaxLength(255).IsRequired();
            entity.Property(player => player.Role).HasMaxLength(10).IsRequired();
        });

        modelBuilder.Entity<Item>(entity =>
        {
            entity.ToTable("Item");
            entity.HasKey(item => item.ItemId);
            entity.Property(item => item.ItemName).HasMaxLength(50).IsRequired();
            entity.HasIndex(item => item.ItemName).IsUnique();
            entity.Property(item => item.Type).HasMaxLength(10).IsRequired();
        });

        modelBuilder.Entity<Inventory>(entity =>
        {
            entity.ToTable("Inventory");
            entity.HasKey(inventory => new { inventory.PlayerId, inventory.ItemId });

            entity.HasOne(inventory => inventory.Player)
                .WithMany(player => player.Inventories)
                .HasForeignKey(inventory => inventory.PlayerId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(inventory => inventory.Item)
                .WithMany(item => item.Inventories)
                .HasForeignKey(inventory => inventory.ItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Purchase>(entity =>
        {
            entity.ToTable("Purchase");
            entity.HasKey(purchase => purchase.PurchaseId);
            entity.Property(purchase => purchase.CreatedAt).HasColumnType("datetime");

            entity.HasOne(purchase => purchase.Player)
                .WithMany(player => player.Purchases)
                .HasForeignKey(purchase => purchase.PlayerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(purchase => purchase.Item)
                .WithMany(item => item.Purchases)
                .HasForeignKey(purchase => purchase.ItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
