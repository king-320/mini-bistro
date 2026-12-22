using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MiniStock.Domain.Entities;
using MiniStock.Domain.Enums;

namespace MiniStock.Infrastructure.Persistence;

/// <summary>
/// مسؤول عن تهيئة قاعدة بيانات SQLite آلياً عند بدء تشغيل التطبيق:
/// فحص وتطبيق الترحيلات المعلّقة عبر MigrateAsync، تفعيل وضع WAL، وزرع بيانات أولية ذرّية وآمنة (Idempotent).
/// </summary>
public static class DbInitializer
{
    /// <summary>
    /// ينفّذ خطوات تهيئة قاعدة البيانات بالترتيب الصحيح دون استخدام EnsureCreatedAsync إطلاقاً.
    /// </summary>
    /// <param name="context">سياق قاعدة البيانات <see cref="AppDbContext"/>.</param>
    /// <param name="logger">مسجّل الأحداث لتوثيق حالة الترحيلات ووضع WAL وعملية الزرع.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    public static async Task InitializeAsync(
        AppDbContext context,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        // أ) فحص الترحيلات المطبّقة سابقاً وتسجيل عددها وأسمائها.
        var appliedMigrations = (await context.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
        logger.LogInformation(
            "الترحيلات المطبّقة سابقاً: {Count} {Migrations}",
            appliedMigrations.Count,
            appliedMigrations.Count > 0 ? $"[{string.Join(", ", appliedMigrations)}]" : "[]");

        // ب) فحص الترحيلات المعلّقة وتطبيقها عبر MigrateAsync عند الحاجة فقط.
        var pendingMigrations = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pendingMigrations.Count > 0)
        {
            logger.LogInformation(
                "تم العثور على {Count} ترحيل/ترحيلات معلّقة: [{Migrations}]. جاري التطبيق...",
                pendingMigrations.Count,
                string.Join(", ", pendingMigrations));

            await context.Database.MigrateAsync(cancellationToken);

            logger.LogInformation("تم تطبيق جميع الترحيلات المعلّقة بنجاح.");
        }
        else
        {
            logger.LogInformation("لا توجد ترحيلات معلّقة — تم تخطّي خطوة الترحيل.");
        }

        // ج) تفعيل وضع WAL خارج أي معاملة صريحة وبعد MigrateAsync لتحسين القراءة المتزامنة مع الكتابة.
        await context.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);
        logger.LogInformation("تم تفعيل وضع journal_mode=WAL لقاعدة بيانات SQLite.");

        // د) زرع البيانات الأولية الآمنة (Idempotent Seed) عند فراغ جدول Products فقط.
        if (await context.Products.AnyAsync(cancellationToken))
        {
            logger.LogInformation("جدول Products يحتوي على بيانات مسبقاً — تم تخطّي زرع البيانات الأولية.");
            return;
        }

        // تنفيذ الزرع بالكامل داخل معاملة قاعدة بيانات واحدة لضمان الذرّية (All-or-Nothing).
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var products = BuildSeedProducts();
        var totalMovements = products.Sum(p => p.Movements.Count);

        await context.Products.AddRangeAsync(products, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "تم زرع البيانات الأولية بنجاح: {ProductCount} منتجاً و {MovementCount} حركة مخزنية.",
            products.Count,
            totalMovements);
    }

    /// <summary>
    /// يبني قائمة المنتجات الـ 10 وحركاتها الـ 17 باستخدام أرقام decimal حصراً (لاحقة m)
    /// وأوقات UTC متسلسلة ومتباعدة زمنياً قبل يوم التشغيل لضمان ترتيب حتمي (الأحدث أولاً).
    /// </summary>
    /// <returns>قائمة المنتجات الأولية مع حركاتها المرتبطة.</returns>
    private static List<Product> BuildSeedProducts()
    {
        var baseUtc = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

        return new List<Product>
        {
            // 1) FLR-001: +50 @ 18 ثم -20 @ 18 => Qty=30.000, Avg=18.0000, Value=540.00, Version=3
            new()
            {
                Code = "FLR-001",
                Name = "All-Purpose Flour",
                Unit = "kg",
                ReorderLevel = 10m,
                QuantityOnHand = 30m,
                AverageCost = 18m,
                Version = 3,
                Movements = new List<StockMovement>
                {
                    new()
                    {
                        Type = MovementType.Receive,
                        Quantity = 50m,
                        UnitCost = 18m,
                        Reference = "PO-SEED-001",
                        Reason = null,
                        CreatedAt = baseUtc.AddHours(1)
                    },
                    new()
                    {
                        Type = MovementType.Issue,
                        Quantity = -20m,
                        UnitCost = 18m,
                        Reference = "KIT-SEED-001",
                        Reason = null,
                        CreatedAt = baseUtc.AddDays(1).AddHours(2)
                    }
                }
            },

            // 2) OIL-001 [منخفض]: +20 @ 120 ثم +10 @ 135 (Avg=125) ثم -26 @ 125 => Qty=4.000, Avg=125.0000, Value=500.00, Version=4
            new()
            {
                Code = "OIL-001",
                Name = "Olive Oil",
                Unit = "L",
                ReorderLevel = 5m,
                QuantityOnHand = 4m,
                AverageCost = 125m,
                Version = 4,
                Movements = new List<StockMovement>
                {
                    new()
                    {
                        Type = MovementType.Receive,
                        Quantity = 20m,
                        UnitCost = 120m,
                        Reference = "PO-SEED-002",
                        Reason = null,
                        CreatedAt = baseUtc.AddHours(2)
                    },
                    new()
                    {
                        Type = MovementType.Receive,
                        Quantity = 10m,
                        UnitCost = 135m,
                        Reference = "PO-SEED-003",
                        Reason = null,
                        CreatedAt = baseUtc.AddDays(2).AddHours(1)
                    },
                    new()
                    {
                        Type = MovementType.Issue,
                        Quantity = -26m,
                        UnitCost = 125m,
                        Reference = "KIT-SEED-002",
                        Reason = null,
                        CreatedAt = baseUtc.AddDays(3).AddHours(3)
                    }
                }
            },

            // 3) CHK-001: +25 @ 95 ثم -10 @ 95 => Qty=15.000, Avg=95.0000, Value=1425.00, Version=3
            new()
            {
                Code = "CHK-001",
                Name = "Chicken Breast",
                Unit = "kg",
                ReorderLevel = 8m,
                QuantityOnHand = 15m,
                AverageCost = 95m,
                Version = 3,
                Movements = new List<StockMovement>
                {
                    new()
                    {
                        Type = MovementType.Receive,
                        Quantity = 25m,
                        UnitCost = 95m,
                        Reference = "PO-SEED-004",
                        Reason = null,
                        CreatedAt = baseUtc.AddHours(3)
                    },
                    new()
                    {
                        Type = MovementType.Issue,
                        Quantity = -10m,
                        UnitCost = 95m,
                        Reference = "KIT-SEED-003",
                        Reason = null,
                        CreatedAt = baseUtc.AddDays(4).AddHours(1)
                    }
                }
            },

            // 4) MOZ-001 [منخفض]: +15 @ 110 ثم -11 @ 110 => Qty=4.000, Avg=110.0000, Value=440.00, Version=3
            new()
            {
                Code = "MOZ-001",
                Name = "Mozzarella Cheese",
                Unit = "kg",
                ReorderLevel = 6m,
                QuantityOnHand = 4m,
                AverageCost = 110m,
                Version = 3,
                Movements = new List<StockMovement>
                {
                    new()
                    {
                        Type = MovementType.Receive,
                        Quantity = 15m,
                        UnitCost = 110m,
                        Reference = "PO-SEED-005",
                        Reason = null,
                        CreatedAt = baseUtc.AddHours(4)
                    },
                    new()
                    {
                        Type = MovementType.Issue,
                        Quantity = -11m,
                        UnitCost = 110m,
                        Reference = "KIT-SEED-004",
                        Reason = null,
                        CreatedAt = baseUtc.AddDays(5).AddHours(2)
                    }
                }
            },

            // 5) TOM-001: +30 @ 14 ثم Adjust -2 @ 14 => Qty=28.000, Avg=14.0000, Value=392.00, Version=3
            new()
            {
                Code = "TOM-001",
                Name = "Fresh Tomatoes",
                Unit = "kg",
                ReorderLevel = 10m,
                QuantityOnHand = 28m,
                AverageCost = 14m,
                Version = 3,
                Movements = new List<StockMovement>
                {
                    new()
                    {
                        Type = MovementType.Receive,
                        Quantity = 30m,
                        UnitCost = 14m,
                        Reference = "PO-SEED-006",
                        Reason = null,
                        CreatedAt = baseUtc.AddHours(5)
                    },
                    new()
                    {
                        Type = MovementType.Adjust,
                        Quantity = -2m,
                        UnitCost = 14m,
                        Reference = null,
                        Reason = "Spoilage found during stocktake",
                        CreatedAt = baseUtc.AddDays(6).AddHours(4)
                    }
                }
            },

            // 6) ONN-001: +25 @ 10 => Qty=25.000, Avg=10.0000, Value=250.00, Version=2
            new()
            {
                Code = "ONN-001",
                Name = "Red Onions",
                Unit = "kg",
                ReorderLevel = 8m,
                QuantityOnHand = 25m,
                AverageCost = 10m,
                Version = 2,
                Movements = new List<StockMovement>
                {
                    new()
                    {
                        Type = MovementType.Receive,
                        Quantity = 25m,
                        UnitCost = 10m,
                        Reference = "PO-SEED-007",
                        Reason = null,
                        CreatedAt = baseUtc.AddHours(6)
                    }
                }
            },

            // 7) COF-001 [منخفض]: +6 @ 340 ثم +4 @ 360 (Avg=348) ثم -6.5 @ 348 => Qty=3.500, Avg=348.0000, Value=1218.00, Version=4
            new()
            {
                Code = "COF-001",
                Name = "Espresso Beans",
                Unit = "kg",
                ReorderLevel = 4m,
                QuantityOnHand = 3.5m,
                AverageCost = 348m,
                Version = 4,
                Movements = new List<StockMovement>
                {
                    new()
                    {
                        Type = MovementType.Receive,
                        Quantity = 6m,
                        UnitCost = 340m,
                        Reference = "PO-SEED-008",
                        Reason = null,
                        CreatedAt = baseUtc.AddDays(1).AddHours(1)
                    },
                    new()
                    {
                        Type = MovementType.Receive,
                        Quantity = 4m,
                        UnitCost = 360m,
                        Reference = "PO-SEED-009",
                        Reason = null,
                        CreatedAt = baseUtc.AddDays(4).AddHours(3)
                    },
                    new()
                    {
                        Type = MovementType.Issue,
                        Quantity = -6.5m,
                        UnitCost = 348m,
                        Reference = "KIT-SEED-005",
                        Reason = null,
                        CreatedAt = baseUtc.AddDays(7).AddHours(2)
                    }
                }
            },

            // 8) MLK-001: +40 @ 22 ثم -15 @ 22 => Qty=25.000, Avg=22.0000, Value=550.00, Version=3
            new()
            {
                Code = "MLK-001",
                Name = "Whole Milk",
                Unit = "L",
                ReorderLevel = 12m,
                QuantityOnHand = 25m,
                AverageCost = 22m,
                Version = 3,
                Movements = new List<StockMovement>
                {
                    new()
                    {
                        Type = MovementType.Receive,
                        Quantity = 40m,
                        UnitCost = 22m,
                        Reference = "PO-SEED-010",
                        Reason = null,
                        CreatedAt = baseUtc.AddDays(2).AddHours(2)
                    },
                    new()
                    {
                        Type = MovementType.Issue,
                        Quantity = -15m,
                        UnitCost = 22m,
                        Reference = "KIT-SEED-006",
                        Reason = null,
                        CreatedAt = baseUtc.AddDays(8).AddHours(1)
                    }
                }
            },

            // 9) SUG-001 [منخفض / بلا حركات]: Qty=0.000, Avg=0.0000, Value=0.00, Version=1
            new()
            {
                Code = "SUG-001",
                Name = "White Sugar",
                Unit = "kg",
                ReorderLevel = 5m,
                QuantityOnHand = 0m,
                AverageCost = 0m,
                Version = 1
            },

            // 10) SLT-001 [منخفض / بلا حركات]: Qty=0.000, Avg=0.0000, Value=0.00, Version=1
            new()
            {
                Code = "SLT-001",
                Name = "Sea Salt",
                Unit = "kg",
                ReorderLevel = 2m,
                QuantityOnHand = 0m,
                AverageCost = 0m,
                Version = 1
            }
        };
    }
}
