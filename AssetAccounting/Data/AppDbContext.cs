using AssetAccounting.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetAccounting.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Asset> Assets => Set<Asset>();
        public DbSet<AssetCategory> AssetCategories => Set<AssetCategory>();
        public DbSet<DepreciationMethod> DepreciationMethods => Set<DepreciationMethod>();
        public DbSet<Location> Locations => Set<Location>();
        public DbSet<Role> Roles => Set<Role>();
        public DbSet<OperationType> OperationTypes => Set<OperationType>();
        public DbSet<DepreciationRecord> DepreciationRecords => Set<DepreciationRecord>();
        public DbSet<AssetOperation> AssetOperations => Set<AssetOperation>();
        public DbSet<User> Users => Set<User>();
        public DbSet<LogEntry> LogEntries => Set<LogEntry>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<AssetCategory>(entity =>
            {
                entity.Property(c => c.Name).IsRequired().HasMaxLength(100);
            });

            modelBuilder.Entity<DepreciationMethod>(entity =>
            {
                entity.HasKey(dm => dm.DepreciationMethodId);
                entity.Property(dm => dm.Name).IsRequired().HasMaxLength(100);
                entity.Property(dm => dm.Description).IsRequired().HasMaxLength(500);
                entity.Property(dm => dm.IsActive).IsRequired();
            });

            modelBuilder.Entity<Location>(entity =>
            {
                entity.Property(l => l.Name).IsRequired().HasMaxLength(100);
            });

            modelBuilder.Entity<Role>(entity =>
            {
                entity.HasIndex(r => r.Name).IsUnique();
                entity.Property(r => r.Name).IsRequired().HasMaxLength(100);
            });

            modelBuilder.Entity<OperationType>(entity =>
            {
                entity.HasIndex(ot => ot.Name).IsUnique();
                entity.Property(ot => ot.Name).IsRequired().HasMaxLength(100);
            });

            modelBuilder.Entity<Asset>(entity =>
            {
                entity.HasIndex(a => a.InventoryNumber).IsUnique();
                entity.Property(a => a.Name).IsRequired().HasMaxLength(200);
                entity.Property(a => a.InventoryNumber).IsRequired().HasMaxLength(50);
                entity.Property(a => a.PurchaseValue).HasPrecision(18, 2);
                entity.Property(a => a.PurchaseDate).HasColumnType("date");
                entity.Property(a => a.WriteOffDate).HasColumnType("date");
                entity.Property(a => a.IsWrittenOff).HasDefaultValue(false);

                entity.HasOne(a => a.Category)
                    .WithMany(c => c.Assets)
                    .HasForeignKey(a => a.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Location)
                    .WithMany(l => l.Assets)
                    .HasForeignKey(a => a.LocationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<DepreciationRecord>(entity =>
            {
                entity.Property(d => d.Period).HasColumnType("date");
                entity.Property(d => d.DepreciationAmount).HasPrecision(18, 2);
                entity.Property(d => d.RemainingValue).HasPrecision(18, 2);

                entity.HasOne(d => d.Asset)
                    .WithMany(a => a.DepreciationRecords)
                    .HasForeignKey(d => d.AssetId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(u => u.Username).IsUnique();
                entity.Property(u => u.Username).IsRequired().HasMaxLength(100);
                entity.Property(u => u.PasswordHash).IsRequired();

                entity.HasOne(u => u.Role)
                    .WithMany(r => r.Users)
                    .HasForeignKey(u => u.RoleId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<AssetOperation>(entity =>
            {
                entity.Property(o => o.OperationDate).HasColumnType("date");
                entity.Property(o => o.Description).HasMaxLength(500);
                entity.Property(o => o.OldValue).HasPrecision(18, 2);
                entity.Property(o => o.NewValue).HasPrecision(18, 2);
                entity.Property(o => o.WriteOffValue).HasPrecision(18, 2);

                entity.HasOne(o => o.Asset)
                    .WithMany(a => a.Operations)
                    .HasForeignKey(o => o.AssetId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(o => o.OperationType)
                    .WithMany(ot => ot.Operations)
                    .HasForeignKey(o => o.OperationTypeId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(o => o.FromLocation)
                    .WithMany()
                    .HasForeignKey(o => o.FromLocationId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(o => o.ToLocation)
                    .WithMany()
                    .HasForeignKey(o => o.ToLocationId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<LogEntry>(entity =>
            {
                entity.HasKey(l => l.LogEntryId);
                entity.Property(l => l.Username).IsRequired().HasMaxLength(100);
                entity.Property(l => l.Action).IsRequired().HasMaxLength(500);
            });
        }
    }
}