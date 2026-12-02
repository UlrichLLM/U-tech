using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using UTech.Domain.Catalog;
using UTech.Domain.Common;
using UTech.Domain.Identity;
using UTech.Domain.Inventory;
using UTech.Infrastructure.Persistence.Entities;

namespace UTech.Infrastructure.Persistence;

public sealed class UTechDbContext(DbContextOptions<UTechDbContext> options) : DbContext(options)
{
    public DbSet<SizeScale> SizeScales => Set<SizeScale>();

    public DbSet<Size> Sizes => Set<Size>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Color> Colors => Set<Color>();

    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();

    public DbSet<ShopSettings> ShopSettings => Set<ShopSettings>();

    public DbSet<User> Users => Set<User>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<ProductVariant> ProductVariants => Set<ProductVariant>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    public DbSet<NumberCounter> NumberCounters => Set<NumberCounter>();

    public DbSet<CashSessionRecord> CashSessions => Set<CashSessionRecord>();

    public DbSet<SaleRecord> Sales => Set<SaleRecord>();

    public DbSet<SaleLineRecord> SaleLines => Set<SaleLineRecord>();

    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();

    public DbSet<SaleCancellationRecord> SaleCancellations => Set<SaleCancellationRecord>();

    public DbSet<CashMovementRecord> CashMovements => Set<CashMovementRecord>();

    public DbSet<CashRemittanceRecord> CashRemittances => Set<CashRemittanceRecord>();

    public DbSet<InvoiceRecord> Invoices => Set<InvoiceRecord>();

    public DbSet<InvoiceLineRecord> InvoiceLines => Set<InvoiceLineRecord>();

    public DbSet<InvoicePaymentRecord> InvoicePayments => Set<InvoicePaymentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SizeScale>(entity =>
        {
            entity.HasKey(sizeScale => sizeScale.Id);
            entity.HasIndex(sizeScale => sizeScale.Code).IsUnique();
            entity.Property(sizeScale => sizeScale.Code).HasMaxLength(32).IsRequired();
            entity.Property(sizeScale => sizeScale.Name).HasMaxLength(80).IsRequired();
            entity.HasData(
                new SizeScale { Id = 1, Code = "LETTERS", Name = "Tailles alphabétiques" },
                new SizeScale { Id = 2, Code = "WOMEN_FR", Name = "Tailles femme FR" },
                new SizeScale { Id = 3, Code = "MEN_PANTS", Name = "Tailles pantalon homme" },
                new SizeScale { Id = 4, Code = "JEANS_W", Name = "Tailles jean en pouces" },
                new SizeScale { Id = 5, Code = "SHOES_EU", Name = "Pointures EU" },
                new SizeScale { Id = 6, Code = "BELT_CM", Name = "Tailles ceinture en cm" },
                new SizeScale { Id = 7, Code = "ONE_SIZE", Name = "Taille unique" });
        });

        modelBuilder.Entity<Size>(entity =>
        {
            entity.HasKey(size => size.Id);
            entity.HasIndex(size => new { size.SizeScaleId, size.Code }).IsUnique();
            entity.Property(size => size.Code).HasMaxLength(8).IsRequired();
            entity.Property(size => size.Label).HasMaxLength(20).IsRequired();
            entity.Property(size => size.IsActive).IsRequired();
            entity.HasOne<SizeScale>().WithMany().HasForeignKey(size => size.SizeScaleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasData(CreateSizes());
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.HasIndex(category => category.Code).IsUnique();
            entity.Property(category => category.Code).HasMaxLength(3).IsRequired();
            entity.Property(category => category.Name).HasMaxLength(80).IsRequired();
            entity.HasOne<SizeScale>().WithMany().HasForeignKey(category => category.SizeScaleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasData(
                new Category { Id = 1, Code = "TSH", Name = "T-shirts", SizeScaleId = 1, SortOrder = 1, IsActive = true },
                new Category { Id = 2, Code = "CHM", Name = "Chemises", SizeScaleId = 1, SortOrder = 2, IsActive = true },
                new Category { Id = 3, Code = "POL", Name = "Polos", SizeScaleId = 1, SortOrder = 3, IsActive = true },
                new Category { Id = 4, Code = "PUL", Name = "Pulls et sweats", SizeScaleId = 1, SortOrder = 4, IsActive = true },
                new Category { Id = 5, Code = "VES", Name = "Vestes et manteaux", SizeScaleId = 1, SortOrder = 5, IsActive = true },
                new Category { Id = 6, Code = "PAN", Name = "Pantalons", SizeScaleId = 3, SortOrder = 6, IsActive = true },
                new Category { Id = 7, Code = "JEA", Name = "Jeans", SizeScaleId = 4, SortOrder = 7, IsActive = true },
                new Category { Id = 8, Code = "SHO", Name = "Shorts", SizeScaleId = 1, SortOrder = 8, IsActive = true },
                new Category { Id = 9, Code = "ROB", Name = "Robes", SizeScaleId = 2, SortOrder = 9, IsActive = true },
                new Category { Id = 10, Code = "JUP", Name = "Jupes", SizeScaleId = 2, SortOrder = 10, IsActive = true },
                new Category { Id = 11, Code = "CHS", Name = "Chaussures", SizeScaleId = 5, SortOrder = 11, IsActive = true },
                new Category { Id = 12, Code = "CEI", Name = "Ceintures", SizeScaleId = 6, SortOrder = 12, IsActive = true },
                new Category { Id = 13, Code = "ACC", Name = "Accessoires", SizeScaleId = 7, SortOrder = 13, IsActive = true });
        });

        modelBuilder.Entity<Color>(entity =>
        {
            entity.HasKey(color => color.Id);
            entity.HasIndex(color => color.Code).IsUnique();
            entity.Property(color => color.Code).HasMaxLength(3).IsRequired();
            entity.Property(color => color.Name).HasMaxLength(40).IsRequired();
            entity.HasData(
                new Color { Id = 1, Code = "NOI", Name = "Noir", IsActive = true },
                new Color { Id = 2, Code = "BLA", Name = "Blanc", IsActive = true },
                new Color { Id = 3, Code = "ROU", Name = "Rouge", IsActive = true },
                new Color { Id = 4, Code = "BLE", Name = "Bleu", IsActive = true },
                new Color { Id = 5, Code = "BMA", Name = "Bleu marine", IsActive = true },
                new Color { Id = 6, Code = "VER", Name = "Vert", IsActive = true },
                new Color { Id = 7, Code = "GRI", Name = "Gris", IsActive = true },
                new Color { Id = 8, Code = "BEI", Name = "Beige", IsActive = true },
                new Color { Id = 9, Code = "MAR", Name = "Marron", IsActive = true },
                new Color { Id = 10, Code = "KAK", Name = "Kaki", IsActive = true },
                new Color { Id = 11, Code = "ROS", Name = "Rose", IsActive = true },
                new Color { Id = 12, Code = "JAU", Name = "Jaune", IsActive = true },
                new Color { Id = 13, Code = "ORA", Name = "Orange", IsActive = true },
                new Color { Id = 14, Code = "VIO", Name = "Violet", IsActive = true });
        });

        modelBuilder.Entity<PaymentMethod>(entity =>
        {
            entity.HasKey(method => method.Id);
            entity.HasIndex(method => method.Code).IsUnique();
            entity.Property(method => method.Code).HasMaxLength(16).IsRequired();
            entity.Property(method => method.Name).HasMaxLength(40).IsRequired();
            entity.HasData(
                new PaymentMethod { Id = 1, Code = "CASH", Name = "Espèces", IsCash = true, IsActive = true, SortOrder = 1 },
                new PaymentMethod { Id = 2, Code = "MVOLA", Name = "MVola", RequiresReference = true, IsActive = true, SortOrder = 2 },
                new PaymentMethod { Id = 3, Code = "ORANGE", Name = "Orange Money", RequiresReference = true, IsActive = true, SortOrder = 3 },
                new PaymentMethod { Id = 4, Code = "AIRTEL", Name = "Airtel Money", RequiresReference = true, IsActive = true, SortOrder = 4 },
                new PaymentMethod { Id = 5, Code = "OTHER", Name = "Autre", IsActive = true, SortOrder = 5 });
        });

        modelBuilder.Entity<ShopSettings>(entity =>
        {
            entity.HasKey(settings => settings.Id);
            entity.ToTable(table => table.HasCheckConstraint("CK_ShopSettings_SingleRow", "Id = 1"));
            entity.Property(settings => settings.ShopName).HasMaxLength(120).IsRequired();
            entity.Property(settings => settings.Currency).HasMaxLength(3).IsRequired();
            entity.Property(settings => settings.Address).HasMaxLength(240);
            entity.Property(settings => settings.Phone).HasMaxLength(40);
            entity.Property(settings => settings.Nif).HasMaxLength(40);
            entity.Property(settings => settings.Stat).HasMaxLength(40);
            entity.Property(settings => settings.TicketFooter).HasMaxLength(500);
            entity.Property(settings => settings.InvoiceLogoBytes).HasColumnType("BLOB");
            entity.Property(settings => settings.PrinterName).HasMaxLength(256);
            entity.HasData(new ShopSettings
            {
                Id = 1,
                ShopName = "U-tech",
                Currency = "MGA",
                TicketFooter = "Échange sous 7 jours avec ticket.",
                ReceiptColumns = 42,
                PrinterEscPosCodePageIndex = 19,
                PrinterDotNetCodePage = 858,
                AllowNegativeStock = false,
                MaxSellerDiscountBp = 0,
                LowStockDefault = 2,
                TaxEnabled = false,
                TaxRateBp = 0
            });
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.HasIndex(user => user.Username)
                .IsUnique()
                .HasDatabaseName("IX_Users_Username");
            entity.Property(user => user.Username).UseCollation("NOCASE").HasMaxLength(40).IsRequired();
            entity.Property(user => user.DisplayName).HasMaxLength(80).IsRequired();
            entity.Property(user => user.Role).HasConversion<string>().HasMaxLength(16).IsRequired();
            entity.Property(user => user.IsActive).IsRequired();
            entity.Property(user => user.FailedAttempts).IsRequired();
            entity.Property(user => user.MustChangePassword).IsRequired();
            entity.OwnsOne(user => user.PasswordHash, passwordHash =>
            {
                passwordHash.Property(hash => hash.Hash).HasColumnName("PasswordHash").HasMaxLength(128);
                passwordHash.Property(hash => hash.Salt).HasColumnName("PasswordSalt").HasMaxLength(64);
                passwordHash.Property(hash => hash.Iterations).HasColumnName("PasswordIterations");
            });
            entity.Navigation(user => user.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(log => log.Id);
            entity.Property(log => log.Action).HasMaxLength(64).IsRequired();
            entity.Property(log => log.EntityType).HasMaxLength(64).IsRequired();
            entity.Property(log => log.DetailsJson).HasMaxLength(2000);
            entity.HasIndex(log => log.AtUtc);
            entity.HasIndex(log => new { log.EntityType, log.EntityId });
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(log => log.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(product => product.Id);
            entity.HasIndex(product => product.Code).IsUnique();
            entity.HasIndex(product => product.Name);
            entity.HasIndex(product => new { product.CategoryId, product.IsActive });
            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_Products_SalePriceAr_NonNegative",
                    "SalePriceAr >= 0");
                table.HasCheckConstraint(
                    "CK_Products_WholesalePriceAr_NonNegative",
                    "WholesalePriceAr >= 0");
            });
            entity.Property(product => product.Code).HasMaxLength(8).IsRequired();
            entity.Property(product => product.Name).HasMaxLength(120).IsRequired();
            entity.Property(product => product.Description).HasMaxLength(500);
            entity.Property(product => product.ImagePath).HasMaxLength(260);
            entity.Property(product => product.ThumbnailPath).HasMaxLength(260);
            entity.Property(product => product.Gender).HasConversion<string>().HasMaxLength(16).IsRequired();
            entity.Property(product => product.SalePrice)
                .HasConversion(new ValueConverter<Money, long>(
                    money => money.Ariary,
                    amount => Money.FromAriary(amount)))
                .HasColumnName("SalePriceAr")
                .IsRequired();
            entity.Property(product => product.WholesalePrice)
                .HasConversion(new ValueConverter<Money, long>(
                    money => money.Ariary,
                    amount => Money.FromAriary(amount)))
                .HasColumnName("WholesalePriceAr")
                .IsRequired();
            entity.Property(product => product.CostPrice)
                .HasConversion(new ValueConverter<Money?, long?>(
                    price => price.HasValue ? price.Value.Ariary : null,
                    amount => amount.HasValue ? Money.FromAriary(amount.Value) : null))
                .HasColumnName("CostPriceAr");
            entity.Property(product => product.IsActive).IsRequired();
            entity.Property(product => product.CreatedAtUtc).IsRequired();
            entity.HasOne<Category>().WithMany().HasForeignKey(product => product.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductVariant>(entity =>
        {
            entity.HasKey(variant => variant.Id);
            entity.HasIndex(variant => variant.Sku).IsUnique();
            entity.HasIndex(variant => variant.Barcode).IsUnique();
            entity.HasIndex(variant => new { variant.ProductId, variant.ColorId, variant.SizeId }).IsUnique();
            entity.ToTable(table =>
            {
                table.HasCheckConstraint("CK_ProductVariants_ReorderLevel_NonNegative", "ReorderLevel >= 0");
                table.HasCheckConstraint(
                    "CK_ProductVariants_PriceOverrideAr_NonNegative",
                    "PriceOverrideAr IS NULL OR PriceOverrideAr >= 0");
            });

            modelBuilder.Entity<StockMovement>(entity =>
            {
                entity.HasKey(movement => movement.Id);
                entity.HasIndex(movement => new { movement.VariantId, movement.CreatedAtUtc });
                entity.Property(movement => movement.Type).HasConversion<string>().HasMaxLength(24).IsRequired();
                entity.Property(movement => movement.QuantityDelta).IsRequired();
                entity.Property(movement => movement.UnitCostAr);
                entity.Property(movement => movement.Reason).HasMaxLength(250);
                entity.Property(movement => movement.ReferenceType).HasMaxLength(40);
                entity.Property(movement => movement.UserId).IsRequired();
                entity.Property(movement => movement.CreatedAtUtc).IsRequired();
                entity.Property(movement => movement.BusinessDate)
                    .HasConversion(
                        date => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                        value => DateOnly.ParseExact(
                            value,
                            "yyyy-MM-dd",
                            System.Globalization.CultureInfo.InvariantCulture))
                    .HasMaxLength(10)
                    .IsRequired();
                entity.ToTable(table =>
                {
                    table.HasCheckConstraint("CK_StockMovements_QuantityDelta_NonZero", "QuantityDelta <> 0");
                    table.HasCheckConstraint(
                        "CK_StockMovements_Type",
                        "Type IN ('Initial', 'Receipt', 'Sale', 'SaleCancellation', 'Adjustment', 'Return')");
                    table.HasCheckConstraint(
                        "CK_StockMovements_TypeQuantity",
                        "(Type IN ('Initial', 'Receipt', 'SaleCancellation', 'Return') AND QuantityDelta > 0) OR (Type = 'Sale' AND QuantityDelta < 0) OR (Type = 'Adjustment' AND QuantityDelta <> 0)");
                    table.HasCheckConstraint("CK_StockMovements_UnitCostAr_NonNegative", "UnitCostAr IS NULL OR UnitCostAr >= 0");
                    table.HasCheckConstraint(
                        "CK_StockMovements_AdjustmentReason",
                        "Type <> 'Adjustment' OR (Reason IS NOT NULL AND length(trim(Reason)) BETWEEN 5 AND 250)");
                    table.HasCheckConstraint(
                        "CK_StockMovements_ReferencePair",
                        "(ReferenceType IS NULL AND ReferenceId IS NULL) OR (ReferenceType IS NOT NULL AND ReferenceId IS NOT NULL)");
                    table.HasCheckConstraint(
                        "CK_StockMovements_ReasonLength",
                        "Reason IS NULL OR length(Reason) <= 250");
                });
                entity.HasOne<ProductVariant>().WithMany().HasForeignKey(movement => movement.VariantId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne<User>().WithMany().HasForeignKey(movement => movement.UserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
            entity.Property(variant => variant.Sku)
                .HasConversion(new ValueConverter<Sku, string>(
                    sku => sku.Value,
                    value => Sku.Create(value).Value))
                .HasMaxLength(64)
                .IsRequired();
            entity.Property(variant => variant.Barcode)
                .HasConversion(new ValueConverter<InternalBarcode, string>(
                    barcode => barcode.Value,
                    value => InternalBarcode.Parse(value).Value))
                .HasMaxLength(13)
                .IsRequired();
            entity.Property(variant => variant.PriceOverride)
                .HasConversion(new ValueConverter<Money?, long?>(
                    price => price.HasValue ? price.Value.Ariary : null,
                    amount => amount.HasValue ? Money.FromAriary(amount.Value) : null))
                .HasColumnName("PriceOverrideAr");
            entity.Property(variant => variant.QuantityOnHand).IsRequired();
            entity.Property(variant => variant.ReorderLevel).IsRequired();
            entity.Property(variant => variant.IsActive).IsRequired();
            entity.HasOne(variant => variant.Product).WithMany().HasForeignKey(variant => variant.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Color>().WithMany().HasForeignKey(variant => variant.ColorId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Size>().WithMany().HasForeignKey(variant => variant.SizeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NumberCounter>(entity =>
        {
            entity.ToTable("Counters");
            entity.HasKey(counter => counter.Name);
            entity.Property(counter => counter.Name).HasMaxLength(64);
            entity.Property(counter => counter.Value).IsRequired();
        });

        modelBuilder.Entity<CashSessionRecord>(entity =>
        {
            entity.HasKey(session => session.Id);
            entity.HasIndex(session => session.Status)
                .IsUnique()
                .HasFilter("\"Status\" = 'Open'");
            entity.Property(session => session.Status).HasMaxLength(16).IsRequired();
            entity.Property(session => session.VarianceReason).HasMaxLength(250);
            entity.Property(session => session.BusinessDate)
                .HasConversion(DateOnlyConverter)
                .HasMaxLength(10)
                .IsRequired();
            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_CashSessions_OpeningFloatAr_NonNegative",
                    "OpeningFloatAr >= 0");
                table.HasCheckConstraint(
                    "CK_CashSessions_Status",
                    "Status IN ('Open', 'Closed')");
                table.HasCheckConstraint(
                    "CK_CashSessions_ClosureData",
                    "Status <> 'Closed' OR (ClosedAtUtc IS NOT NULL AND CashCountedAr >= 0 AND CashExpectedAr >= 0 AND VarianceAr = CashCountedAr - CashExpectedAr AND length(trim(COALESCE(VarianceReason, ''))) BETWEEN 0 AND 250 AND FloatLeftAr >= 0 AND FloatLeftAr <= CashCountedAr AND RemittanceAr = CashCountedAr - FloatLeftAr)");
            });
            entity.HasOne<User>().WithMany().HasForeignKey(session => session.OpenedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SaleRecord>(entity =>
        {
            entity.HasKey(sale => sale.Id);
            entity.HasIndex(sale => sale.TicketNumber).IsUnique();
            entity.HasIndex(sale => new { sale.BusinessDate, sale.Status });
            entity.HasIndex(sale => sale.CashSessionId);
            entity.Property(sale => sale.TicketNumber).HasMaxLength(32).IsRequired();
            entity.Property(sale => sale.Status).HasMaxLength(16).IsRequired();
            entity.Property(sale => sale.BusinessDate)
                .HasConversion(DateOnlyConverter)
                .HasMaxLength(10)
                .IsRequired();
            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_Sales_Amounts",
                    "SubtotalAr >= 0 AND DiscountAr >= 0 AND TotalAr >= 0 AND TotalAr = SubtotalAr - DiscountAr");
                table.HasCheckConstraint(
                    "CK_Sales_Status",
                    "Status IN ('Completed', 'Cancelled')");
            });
            entity.HasOne<CashSessionRecord>().WithMany().HasForeignKey(sale => sale.CashSessionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(sale => sale.SoldByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SaleLineRecord>(entity =>
        {
            entity.HasKey(line => line.Id);
            entity.HasIndex(line => line.VariantId);
            entity.Property(line => line.SkuSnapshot).HasMaxLength(64).IsRequired();
            entity.Property(line => line.DescriptionSnapshot).HasMaxLength(200).IsRequired();
            entity.Property(line => line.PriceTier).HasMaxLength(16).HasDefaultValue("Retail").IsRequired();
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_SaleLines_Amounts",
                "Quantity > 0 AND UnitPriceAr >= 0 AND LineDiscountAr >= 0 AND LineTotalAr >= 0"));
            entity.HasOne<SaleRecord>().WithMany().HasForeignKey(line => line.SaleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductVariant>().WithMany().HasForeignKey(line => line.VariantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PaymentRecord>(entity =>
        {
            entity.HasKey(payment => payment.Id);
            entity.Property(payment => payment.Reference).HasMaxLength(120);
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Payments_Amounts",
                "AmountAr > 0 AND ChangeAr >= 0 AND (TenderedAr IS NULL OR TenderedAr >= AmountAr)"));
            entity.HasOne<SaleRecord>().WithMany().HasForeignKey(payment => payment.SaleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PaymentMethod>().WithMany().HasForeignKey(payment => payment.PaymentMethodId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SaleCancellationRecord>(entity =>
        {
            entity.HasKey(cancellation => cancellation.Id);
            entity.HasIndex(cancellation => cancellation.SaleId).IsUnique();
            entity.Property(cancellation => cancellation.Reason).HasMaxLength(250).IsRequired();
            entity.Property(cancellation => cancellation.BusinessDate)
                .HasConversion(DateOnlyConverter)
                .HasMaxLength(10)
                .IsRequired();
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_SaleCancellations_Reason",
                "length(trim(Reason)) BETWEEN 5 AND 250"));
            entity.HasOne<SaleRecord>().WithMany().HasForeignKey(cancellation => cancellation.SaleId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(cancellation => cancellation.CancelledByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<PaymentMethod>().WithMany()
                .HasForeignKey(cancellation => cancellation.RefundPaymentMethodId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CashMovementRecord>(entity =>
        {
            entity.HasKey(movement => movement.Id);
            entity.HasIndex(movement => movement.CashSessionId);
            entity.Property(movement => movement.Type).HasMaxLength(16).IsRequired();
            entity.Property(movement => movement.Reason).HasMaxLength(250).IsRequired();
            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_CashMovements_Amount",
                    "AmountAr <> 0");
                table.HasCheckConstraint(
                    "CK_CashMovements_Type",
                    "Type IN ('Expense', 'Withdrawal', 'Deposit', 'Refund')");
                table.HasCheckConstraint(
                    "CK_CashMovements_Reason",
                    "length(trim(Reason)) BETWEEN 5 AND 250");
                table.HasCheckConstraint(
                    "CK_CashMovements_RefundIsNegative",
                    "Type <> 'Refund' OR AmountAr < 0");
            });
            entity.HasOne<CashSessionRecord>().WithMany().HasForeignKey(movement => movement.CashSessionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany().HasForeignKey(movement => movement.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<SaleRecord>().WithMany().HasForeignKey(movement => movement.ReferenceSaleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CashRemittanceRecord>(entity =>
        {
            entity.HasKey(remittance => remittance.Id);
            entity.HasIndex(remittance => remittance.CashSessionId).IsUnique();
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_CashRemittances_Amount",
                "AmountAr >= 0"));
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_CashRemittances_Confirmation",
                "(ConfirmedByUserId IS NULL AND ConfirmedAtUtc IS NULL) OR (ConfirmedByUserId IS NOT NULL AND ConfirmedAtUtc IS NOT NULL)"));
            entity.HasOne<CashSessionRecord>().WithMany()
                .HasForeignKey(remittance => remittance.CashSessionId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany()
                .HasForeignKey(remittance => remittance.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<User>().WithMany()
                .HasForeignKey(remittance => remittance.ConfirmedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InvoiceRecord>(entity =>
        {
            entity.HasKey(invoice => invoice.Id);
            entity.HasIndex(invoice => invoice.SaleId).IsUnique();
            entity.HasIndex(invoice => invoice.Number).IsUnique();
            entity.Property(invoice => invoice.Number).HasMaxLength(32).IsRequired();
            entity.Property(invoice => invoice.BusinessDate)
                .HasConversion(DateOnlyConverter)
                .HasMaxLength(10)
                .IsRequired();
            entity.Property(invoice => invoice.CustomerName).HasMaxLength(120).IsRequired();
            entity.Property(invoice => invoice.CustomerNif).HasMaxLength(40);
            entity.Property(invoice => invoice.CustomerAddress).HasMaxLength(240);
            entity.Property(invoice => invoice.ShopName).HasMaxLength(120).IsRequired();
            entity.Property(invoice => invoice.ShopAddress).HasMaxLength(240);
            entity.Property(invoice => invoice.ShopPhone).HasMaxLength(40);
            entity.Property(invoice => invoice.ShopNif).HasMaxLength(40);
            entity.Property(invoice => invoice.ShopStat).HasMaxLength(40);
            entity.Property(invoice => invoice.ShopLogoBytes).HasColumnType("BLOB");
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_Invoices_Amounts",
                "SubtotalAr >= 0 AND DiscountAr >= 0 AND TotalAr >= 0 AND TotalAr = SubtotalAr - DiscountAr"));
            entity.HasOne<SaleRecord>().WithMany().HasForeignKey(invoice => invoice.SaleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InvoiceLineRecord>(entity =>
        {
            entity.HasKey(line => line.Id);
            entity.Property(line => line.Description).HasMaxLength(200).IsRequired();
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_InvoiceLines_Amounts",
                "Quantity > 0 AND UnitPriceAr >= 0 AND DiscountAr >= 0 AND TotalAr >= 0"));
            entity.HasOne<InvoiceRecord>().WithMany().HasForeignKey(line => line.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InvoicePaymentRecord>(entity =>
        {
            entity.HasKey(payment => payment.Id);
            entity.Property(payment => payment.Method).HasMaxLength(40).IsRequired();
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_InvoicePayments_Amount",
                "AmountAr > 0"));
            entity.HasOne<InvoiceRecord>().WithMany().HasForeignKey(payment => payment.InvoiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static readonly ValueConverter<DateOnly, string> DateOnlyConverter = new(
        date => date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
        value => DateOnly.ParseExact(
            value,
            "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture));

    private static Size[] CreateSizes()
    {
        var sizes = new List<Size>();
        var id = 1;
        AddScale(1, ["XS", "S", "M", "L", "XL", "XXL", "3XL"]);
        AddScale(2, ["34", "36", "38", "40", "42", "44", "46", "48"]);
        AddScale(3, ["38", "40", "42", "44", "46", "48", "50", "52"]);
        AddScale(4, ["28", "29", "30", "31", "32", "33", "34", "36", "38", "40"]);
        AddScale(5, ["35", "36", "37", "38", "39", "40", "41", "42", "43", "44", "45", "46", "47"]);
        AddScale(6, ["85", "90", "95", "100", "105", "110", "115", "120"]);
        AddScale(7, ["TU"]);
        return [.. sizes];

        void AddScale(long scaleId, string[] codes)
        {
            for (var index = 0; index < codes.Length; index++)
            {
                sizes.Add(new Size
                {
                    Id = id++,
                    SizeScaleId = scaleId,
                    Code = codes[index],
                    Label = codes[index],
                    SortOrder = index,
                    IsActive = true
                });
            }
        }
    }
}
