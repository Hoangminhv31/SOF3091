using DuanNet.Models;
using Microsoft.EntityFrameworkCore;

namespace DuanNet.Data;

public class StoreDbContext(DbContextOptions<StoreDbContext> options) : DbContext(options)
{
    public DbSet<StaffUser> StaffUsers => Set<StaffUser>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<SalesOrder> Orders => Set<SalesOrder>();
    public DbSet<SalesOrderItem> OrderItems => Set<SalesOrderItem>();
    public DbSet<SalesShift> SalesShifts => Set<SalesShift>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StaffUser>(entity =>
        {
            entity.ToTable("StaffUsers", table =>
            {
                table.HasCheckConstraint("CK_StaffUsers_Role", "[Role] IN ('Admin', 'Staff')");
                table.HasCheckConstraint("CK_StaffUsers_ApprovalStatus", "[ApprovalStatus] IN ('Pending', 'Approved', 'Rejected')");
            });
            entity.HasKey(x => x.StaffUserId);
            entity.HasIndex(x => x.UserName).IsUnique();
            entity.Property(x => x.UserName).HasMaxLength(60).IsRequired();
            entity.Property(x => x.FullName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30);
            entity.Property(x => x.Email).HasMaxLength(254);
            entity.HasIndex(x => x.Email).IsUnique().HasFilter("[Email] IS NOT NULL");
            entity.Property(x => x.Address).HasMaxLength(250);
            entity.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            entity.Property(x => x.Role).HasMaxLength(20).IsRequired();
            entity.Property(x => x.ApprovalStatus).HasMaxLength(20).IsRequired();
            entity.Property(x => x.MustChangePassword).HasDefaultValue(false).IsRequired();
            entity.Property(x => x.CreatedAt).HasColumnType("datetime2");
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.ToTable("PasswordResetTokens");
            entity.HasKey(x => x.PasswordResetTokenId);
            entity.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(x => new { x.StaffUserId, x.ExpiresAt });
            entity.HasOne<StaffUser>().WithMany().HasForeignKey(x => x.StaffUserId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(x => x.CategoryId);
            entity.HasIndex(x => x.Name).IsUnique();
            entity.Property(x => x.Name).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(300);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products", table =>
            {
                table.HasCheckConstraint("CK_Products_Price", "[Price] > 0");
            });
            entity.HasKey(x => x.ProductId);
            entity.Property(x => x.Name).HasMaxLength(140).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.Property(x => x.Price).HasPrecision(18, 2);
            entity.Property(x => x.ImageUrl).HasMaxLength(500);
            entity.Property(x => x.CreatedAt).HasColumnType("datetime2");
            entity.HasIndex(x => x.CategoryId);
            entity.HasOne(x => x.Category).WithMany(x => x.Products).HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_Products_Categories");
        });

        modelBuilder.Entity<SalesOrder>(entity =>
        {
            entity.ToTable("Orders", table =>
            {
                table.HasCheckConstraint("CK_Orders_Status", "[Status] IN ('Pending', 'Confirmed', 'Completed', 'Cancelled')");
                table.HasCheckConstraint("CK_Orders_Total", "[Total] >= 0");
                table.HasCheckConstraint("CK_Orders_TableNumber", "[TableNumber] IS NULL OR [TableNumber] BETWEEN 1 AND 100");
                table.HasCheckConstraint("CK_Orders_PaymentMethod", "[PaymentMethod] IN ('Cash', 'BankTransfer')");
                table.HasCheckConstraint("CK_Orders_PaymentStatus", "[PaymentStatus] IN ('Unpaid', 'Paid')");
                table.HasCheckConstraint("CK_Orders_FulfillmentType", "[FulfillmentType] IN ('Pickup', 'DineIn', 'Delivery')");
                table.HasCheckConstraint("CK_Orders_DeliveryStatus", "[DeliveryStatus] IS NULL OR [DeliveryStatus] BETWEEN 0 AND 6");
            });
            entity.HasKey(x => x.OrderId);
            entity.HasIndex(x => x.OrderCode).IsUnique();
            entity.HasIndex(x => x.CreatedAt).IsDescending();
            entity.HasIndex(x => x.Status);
            entity.HasIndex(x => x.ShiftId);
            entity.HasIndex(x => x.TrackingNumber).IsUnique().HasFilter("[TrackingNumber] IS NOT NULL");
            entity.Property(x => x.OrderCode).HasMaxLength(32).IsRequired();
            entity.Property(x => x.CustomerName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Phone).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Note).HasMaxLength(500);
            entity.Property(x => x.CancellationReason).HasMaxLength(300);
            entity.Property(x => x.CancelledAt).HasColumnType("datetime2");
            entity.Property(x => x.CompletedAt).HasColumnType("datetime2");
            entity.Property(x => x.Status).HasMaxLength(20).IsRequired();
            entity.Property(x => x.FulfillmentType).HasMaxLength(20).IsRequired();
            entity.Property(x => x.DeliveryAddress).HasMaxLength(300);
            entity.Property(x => x.City).HasMaxLength(100);
            entity.Property(x => x.PaymentMethod).HasMaxLength(30).IsRequired();
            entity.Property(x => x.PaymentStatus).HasMaxLength(20).IsRequired();
            entity.Property(x => x.TransferMemo).HasMaxLength(50);
            entity.Property(x => x.Total).HasPrecision(18, 2);
            entity.Property(x => x.ShippingFee).HasPrecision(18, 2);
            entity.Property(x => x.ShippingProvider).HasMaxLength(50);
            entity.Property(x => x.TrackingNumber).HasMaxLength(100);
            entity.Property(x => x.ShippingFailureReason).HasMaxLength(500);
            entity.Property(x => x.CreatedAt).HasColumnType("datetime2");
            entity.Property(x => x.ShippingCreationStartedAt).HasColumnType("datetime2");
            entity.HasOne(x => x.StaffUser).WithMany().HasForeignKey(x => x.StaffUserId)
                .OnDelete(DeleteBehavior.SetNull).HasConstraintName("FK_Orders_StaffUsers");
            entity.HasOne(x => x.Shift).WithMany().HasForeignKey(x => x.ShiftId)
                .OnDelete(DeleteBehavior.SetNull).HasConstraintName("FK_Orders_SalesShifts");
            entity.HasOne(x => x.CancelledByStaffUser).WithMany().HasForeignKey(x => x.CancelledByStaffUserId)
                .OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_Orders_CancelledByStaffUsers");
        });

        modelBuilder.Entity<SalesOrderItem>(entity =>
        {
            entity.ToTable("OrderItems", table =>
            {
                table.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0");
                table.HasCheckConstraint("CK_OrderItems_UnitPrice", "[UnitPrice] > 0");
                table.HasCheckConstraint("CK_OrderItems_LineTotal", "[LineTotal] >= 0");
            });
            entity.HasKey(x => x.OrderItemId);
            entity.Property(x => x.ProductName).HasMaxLength(140).IsRequired();
            entity.Property(x => x.UnitPrice).HasPrecision(18, 2);
            entity.Property(x => x.LineTotal).HasPrecision(18, 2);
            entity.HasIndex(x => x.OrderId);
            entity.HasOne(x => x.Order).WithMany(x => x.Items).HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade).HasConstraintName("FK_OrderItems_Orders");
            entity.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_OrderItems_Products");
        });

        modelBuilder.Entity<SalesShift>(entity =>
        {
            entity.ToTable("SalesShifts", table =>
                table.HasCheckConstraint("CK_SalesShifts_Cash", "[OpeningCash] >= 0 AND ([ExpectedCashAtClose] IS NULL OR [ExpectedCashAtClose] >= 0) AND ([CountedCash] IS NULL OR [CountedCash] >= 0)"));
            entity.HasKey(x => x.ShiftId);
            entity.HasIndex(x => x.StaffUserId).IsUnique().HasFilter("[ClosedAt] IS NULL");
            entity.Property(x => x.StartedAt).HasColumnType("datetime2");
            entity.Property(x => x.ClosedAt).HasColumnType("datetime2");
            entity.Property(x => x.OpeningCash).HasPrecision(18, 2);
            entity.Property(x => x.ExpectedCashAtClose).HasPrecision(18, 2);
            entity.Property(x => x.CountedCash).HasPrecision(18, 2);
            entity.Property(x => x.ClosingNote).HasMaxLength(300);
            entity.HasOne(x => x.StaffUser).WithMany().HasForeignKey(x => x.StaffUserId)
                .OnDelete(DeleteBehavior.Restrict).HasConstraintName("FK_SalesShifts_StaffUsers");
        });
    }
}
