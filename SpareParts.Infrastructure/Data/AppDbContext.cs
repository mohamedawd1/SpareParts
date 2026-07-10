// ============================================================
// FILE: SpareParts.Infrastructure/Data/AppDbContext.cs
// REPLACE the entire OnModelCreating method
// Only the changed/added configs are explained with comments
// ============================================================
using Microsoft.EntityFrameworkCore;
using SpareParts.Domain.Entities;

namespace SpareParts.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Part> Parts => Set<Part>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerPayment> CustomerPayments => Set<CustomerPayment>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierTransaction> SupplierTransactions => Set<SupplierTransaction>();
    public DbSet<SupplierPurchaseItem> SupplierPurchaseItems => Set<SupplierPurchaseItem>();
    public DbSet<SaleInvoice> SaleInvoices => Set<SaleInvoice>();
    public DbSet<SaleInvoiceItem> SaleInvoiceItems => Set<SaleInvoiceItem>();
    public DbSet<Workshop> Workshops => Set<Workshop>();
    public DbSet<Machine> Machines => Set<Machine>();
    public DbSet<MachineTransaction> MachineTransactions => Set<MachineTransaction>();
    public DbSet<MachineTransactionItem> MachineTransactionItems => Set<MachineTransactionItem>();
    public DbSet<CashDrawer> CashDrawer => Set<CashDrawer>();
    public DbSet<DrawerTransaction> DrawerTransactions => Set<DrawerTransaction>();
    public DbSet<FuelState> FuelState => Set<FuelState>();
    public DbSet<FuelTransaction> FuelTransactions => Set<FuelTransaction>();
    public DbSet<FuelInvoice> FuelInvoices => Set<FuelInvoice>();
    public DbSet<SaleReturn> SaleReturns => Set<SaleReturn>();
    public DbSet<SaleReturnItem> SaleReturnItems => Set<SaleReturnItem>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    private static readonly DateTime SeedDate =
        new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    protected override void OnModelCreating(ModelBuilder mb)
    {
        base.OnModelCreating(mb);

        // ── Parts ────────────────────────────────────────────
        mb.Entity<Part>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.BuyPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.SellPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
            // CHANGED: unique index (was non-unique) — Fix 2
            e.HasIndex(x => x.Name).IsUnique();
        });

        // ── Customers ────────────────────────────────────────
        mb.Entity<Customer>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.OpeningBalance).HasColumnType("decimal(18,2)").HasDefaultValue(0m);
            e.Property(x => x.TotalDebt).HasColumnType("decimal(18,2)");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            // NEW: unique index — Fix 2
            e.HasIndex(x => x.Name).IsUnique();
        });

        mb.Entity<CustomerPayment>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.Customer)
             .WithMany(c => c.Payments)
             .HasForeignKey(x => x.CustomerId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Suppliers ────────────────────────────────────────
        mb.Entity<Supplier>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Balance).HasColumnType("decimal(18,2)");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        mb.Entity<SupplierTransaction>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TxType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.RunningBalance).HasColumnType("decimal(18,2)");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.Supplier)
             .WithMany(s => s.Transactions)
             .HasForeignKey(x => x.SupplierId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<SupplierPurchaseItem>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)");
            e.HasOne(x => x.SupplierTransaction)
             .WithMany(t => t.PurchaseItems)
             .HasForeignKey(x => x.SupplierTransactionId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Part)
             .WithMany(p => p.SupplierPurchaseItems)
             .HasForeignKey(x => x.PartId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Sale Invoices ────────────────────────────────────
        mb.Entity<SaleInvoice>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.InvoiceNumber).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.InvoiceNumber).IsUnique();
            e.Property(x => x.SaleType).HasMaxLength(10).IsRequired();
            e.Property(x => x.TotalAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.PaidAmount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Remaining).HasColumnType("decimal(18,2)");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.CustomerId);
            e.HasOne(x => x.Customer)
             .WithMany(c => c.SaleInvoices)
             .HasForeignKey(x => x.CustomerId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<SaleInvoiceItem>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.BuyPriceAtSale).HasColumnType("decimal(18,2)");
            e.Property(x => x.LineTotal).HasColumnType("decimal(18,2)");
            e.Property(x => x.PartSource).HasMaxLength(20).HasDefaultValue("Stock");
            e.HasOne(x => x.SaleInvoice)
             .WithMany(i => i.Items)
             .HasForeignKey(x => x.SaleInvoiceId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Part)
             .WithMany(p => p.SaleInvoiceItems)
             .HasForeignKey(x => x.PartId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Machine)
             .WithMany()
             .HasForeignKey(x => x.MachineId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Workshops & Machines ─────────────────────────────
        mb.Entity<Workshop>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
        });

        mb.Entity<Machine>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Balance).HasColumnType("decimal(18,2)");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(x => x.WorkshopId);
            e.HasOne(x => x.Workshop)
             .WithMany(w => w.Machines)
             .HasForeignKey(x => x.WorkshopId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<MachineTransaction>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TxType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.RunningBalance).HasColumnType("decimal(18,2)");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(x => x.MachineId);
            e.HasIndex(x => x.CreatedAt);
            e.HasOne(x => x.Machine)
             .WithMany(m => m.Transactions)
             .HasForeignKey(x => x.MachineId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Customer)
             .WithMany(c => c.MachineTransactions)
             .HasForeignKey(x => x.CustomerId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<MachineTransactionItem>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.LineTotal).HasColumnType("decimal(18,2)");
            e.HasOne(x => x.MachineTransaction)
             .WithMany(t => t.Items)
             .HasForeignKey(x => x.MachineTransactionId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Part)
             .WithMany(p => p.MachineTransactionItems)
             .HasForeignKey(x => x.PartId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Cash Drawer ──────────────────────────────────────
        mb.Entity<CashDrawer>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Balance).HasColumnType("decimal(18,2)");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasData(new CashDrawer { Id = 1, Balance = 0, UpdatedAt = SeedDate });
        });

        mb.Entity<DrawerTransaction>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TxType).HasMaxLength(30).IsRequired();
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.BalanceAfter).HasColumnType("decimal(18,2)");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(x => x.CreatedAt);
            e.HasIndex(x => x.TxType);
            e.HasOne(x => x.SaleInvoice)
             .WithMany()
             .HasForeignKey(x => x.SaleInvoiceId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SupplierTransaction)
             .WithMany()
             .HasForeignKey(x => x.SupplierTransactionId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.MachineTransaction)
             .WithMany()
             .HasForeignKey(x => x.MachineTransactionId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Fuel ─────────────────────────────────────────────
        mb.Entity<FuelState>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.StockLiters).HasColumnType("decimal(18,3)");
            e.Property(x => x.BuyPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.SellPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasData(new FuelState
            {
                Id = 1,
                StockLiters = 0,
                BuyPrice = 17,
                SellPrice = 20,
                UpdatedAt = SeedDate
            });
        });

        mb.Entity<FuelTransaction>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.TxType).HasMaxLength(20).IsRequired();
            e.Property(x => x.Liters).HasColumnType("decimal(18,3)");
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Profit).HasColumnType("decimal(18,2)");
            e.Property(x => x.BuyPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.SellPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(x => x.CreatedAt);
        });

        // ── FuelInvoice ───────────────────────────────────────
        mb.Entity<FuelInvoice>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.InvoiceNumber).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.InvoiceNumber).IsUnique();
            e.Property(x => x.Liters).HasColumnType("decimal(18,3)");
            e.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            e.Property(x => x.Profit).HasColumnType("decimal(18,2)");
            e.Property(x => x.BuyPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.SellPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.RefundedLiters).HasColumnType("decimal(18,3)");
            e.Property(x => x.SaleType).HasMaxLength(10).HasDefaultValue("Cash");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(x => x.CreatedAt);
            e.HasOne(x => x.Customer)
             .WithMany(c => c.FuelInvoices)
             .HasForeignKey(x => x.CustomerId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── SaleReturn ───────────────────────────────────────
        mb.Entity<SaleReturn>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.ReturnType).HasMaxLength(10).IsRequired();
            e.Property(x => x.TotalRefund).HasColumnType("decimal(18,2)");
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasOne(x => x.SaleInvoice)
             .WithMany()
             .HasForeignKey(x => x.SaleInvoiceId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<SaleReturnItem>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.UnitPrice).HasColumnType("decimal(18,2)");
            e.Property(x => x.LineTotal).HasColumnType("decimal(18,2)");
            e.HasOne(x => x.SaleReturn)
             .WithMany(r => r.Items)
             .HasForeignKey(x => x.SaleReturnId)
             .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Part)
             .WithMany()
             .HasForeignKey(x => x.PartId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ── Appointments ──────────────────────────────────────
        mb.Entity<Appointment>(e => {
            e.HasKey(x => x.Id);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.ExpectedAmount).HasColumnType("decimal(18,2)").HasDefaultValue(0m);
            e.Property(x => x.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            e.HasIndex(x => x.AppointmentAt);
            e.HasIndex(x => x.Status);
            e.HasOne(x => x.Customer)
             .WithMany()
             .HasForeignKey(x => x.CustomerId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.SaleInvoice)
             .WithMany()
             .HasForeignKey(x => x.SaleInvoiceId)
             .IsRequired(false)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ════════════════════════════════════════════════════
        // FIX 3 — GLOBAL UTC ENFORCEMENT (must stay LAST)
        // ────────────────────────────────────────────────────
        // Walks every entity/property registered above and
        // applies UtcDateTimeConverter to any DateTime or
        // DateTime? column. This guarantees Kind=Utc on every
        // read from the database, regardless of which service
        // wrote the row or which DateTime property it is —
        // including ones added in the future.
        // ════════════════════════════════════════════════════
        foreach (var entityType in mb.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(UtcDateTimeConverter.Instance);
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(UtcDateTimeConverter.NullableInstance);
                }
            }
        }
    }
}