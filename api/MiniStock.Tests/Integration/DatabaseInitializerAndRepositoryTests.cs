using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniStock.Application.Common.Exceptions;
using MiniStock.Application.DTOs.Products;
using MiniStock.Domain.Entities;
using Xunit;

namespace MiniStock.Tests.Integration;

/// <summary>
/// اختبارات تكامل على ملفات SQLite حقيقية مؤقتة تتحقق من:
/// أمان تكرار <c>DbInitializer.InitializeAsync</c> (Idempotency)، وضع WAL،
/// استعلامات <c>ProductRepository</c> (فلتر المخزون المنخفض عبر <c>ef_compare</c>، تهريب <c>%</c>، وتطبيع الترقيم)،
/// وقيود قاعدة البيانات الحقيقية (<c>CHECK</c>، <c>UNIQUE</c>، و <c>FOREIGN KEY</c>).
/// </summary>
public sealed class DatabaseInitializerAndRepositoryTests
{
    private static readonly string[] ExpectedLowStockCodes =
    [
        "COF-001",
        "MOZ-001",
        "OIL-001",
        "SLT-001",
        "SUG-001"
    ];

    /// <summary>
    /// يتحقق أن استدعاء <c>DbInitializer.InitializeAsync</c> مرتين متتاليتين على ملف SQLite جديد تماماً
    /// (لم تُطبَّق عليه MigrateAsync مسبقاً) آمن ولا يكرر البيانات، ويفعّل وضع WAL.
    /// </summary>
    [Fact]
    public async Task DbInitializer_InitializeAsync_CalledTwice_IsIdempotentAndEnablesWal()
    {
        // Arrange — ملف SQLite مؤقت جديد تماماً لم تُطبَّق عليه الترحيلات بعد.
        await using var db = TempSqliteDatabase.CreateUninitialized();

        // Act — تشغيل التهيئة الكاملة مرتين متتاليتين لمحاكاة التشغيل الأول والثاني للتطبيق.
        await db.InitializeWithSeedAsync();
        await db.InitializeWithSeedAsync();

        // Assert — الفحص من سياق جديد تماماً للتحقق من البيانات المحفوظة فعلياً ووضع WAL.
        await using var harness = db.CreateHarness();
        var productCount = await harness.Context.Products.CountAsync();
        var movementCount = await harness.Context.StockMovements.CountAsync();
        var lowStock = await harness.ProductRepository.GetPagedAsync(
            new ProductQueryParameters { LowStockOnly = true, PageSize = 20 });
        var valuation = await harness.ValuationService.GetReportAsync();

        string? journalMode;
        await using (var connection = new SqliteConnection(db.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA journal_mode;";
            journalMode = Convert.ToString(await command.ExecuteScalarAsync());
        }

        Assert.Equal(10, productCount);
        Assert.Equal(17, movementCount);
        Assert.Equal(5, lowStock.TotalCount);
        Assert.Equal(ExpectedLowStockCodes, lowStock.Items.Select(p => p.Code).OrderBy(c => c).ToArray());
        Assert.Equal(5315.00m, valuation.GrandTotal);
        Assert.Equal("wal", journalMode, ignoreCase: true);
    }

    /// <summary>
    /// يتحقق من أن فلتر <c>LowStockOnly = true</c> في <c>ProductRepository.GetPagedAsync</c>
    /// يعمل بدقة عبر <c>ef_compare</c> ويعيد المنتجات الخمسة المنخفضة فقط دون CHK-001 أو ONN-001.
    /// </summary>
    [Fact]
    public async Task ProductRepository_GetPagedAsync_LowStockOnly_UsesEfCompareAndReturnsExactFiveProducts()
    {
        // Arrange — قاعدة مؤقتة مزروعة بالبيانات الأولية الرسمية.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: true);
        await using var harness = db.CreateHarness();

        // Act — جلب المنتجات منخفضة المخزون فقط.
        var result = await harness.ProductRepository.GetPagedAsync(
            new ProductQueryParameters { LowStockOnly = true, PageSize = 20 });
        var codes = result.Items.Select(p => p.Code).OrderBy(c => c).ToArray();

        // Assert — مطابقة الأكواد الخمسة واستبعاد المنتجين ذوي الرصيد الكافي صراحةً.
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(ExpectedLowStockCodes, codes);
        Assert.DoesNotContain("CHK-001", codes);
        Assert.DoesNotContain("ONN-001", codes);
    }

    /// <summary>
    /// يتحقق من تهريب محرف البحث <c>%</c> والبحث غير الحساس لحالة الأحرف وتطبيع معاملات الترقيم.
    /// </summary>
    [Fact]
    public async Task ProductRepository_GetPagedAsync_SearchEscapesWildcardAndNormalizesPagination()
    {
        // Arrange — قاعدة مؤقتة مزروعة بالبيانات الأولية الرسمية.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: true);
        await using var harness = db.CreateHarness();

        // Act — تنفيذ استعلامات البحث والتطبيع.
        var wildcardResult = await harness.ProductRepository.GetPagedAsync(
            new ProductQueryParameters { Search = "%" });
        var oilResult = await harness.ProductRepository.GetPagedAsync(
            new ProductQueryParameters { Search = "oil" });
        var normalizedResult = await harness.ProductRepository.GetPagedAsync(
            new ProductQueryParameters { Page = -5, PageSize = 999 });

        // Assert — تهريب % يعيد صفراً، oil يعيد OIL-001 فقط، والترقيم يُطبّع إلى (1, 100).
        Assert.Equal(0, wildcardResult.TotalCount);
        Assert.Empty(wildcardResult.Items);
        Assert.Equal(1, oilResult.TotalCount);
        Assert.Equal("OIL-001", oilResult.Items[0].Code);
        Assert.Equal(1, normalizedResult.Page);
        Assert.Equal(100, normalizedResult.PageSize);
    }

    /// <summary>
    /// يتحقق أن قيود CHECK في SQLite (بصيغة <c>CAST(... AS REAL) &gt;= 0</c>) ترفض إدخال كمية سالبة أو متوسط سالب.
    /// يُستخدم سياق <c>AppDbContext</c> منفصل لكل محاولة لأن السياق الفاشل يبقى محتفظاً بالكيان بحالة Added.
    /// </summary>
    [Fact]
    public async Task SqliteCheckConstraints_RejectNegativeQuantityAndNegativeAverageCost()
    {
        // Arrange — قاعدة مؤقتة فارغة بنفس المخطط وقيود CHECK.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: false);

        // Act — المحاولة الأولى: إدراج كمية سالبة في سياق مستقل.
        DbUpdateException negativeQtyException;
        await using (var qtyContext = db.CreateDbContext())
        {
            qtyContext.Products.Add(new Product
            {
                Code = "NEG-QTY",
                Name = "Negative Qty",
                Unit = "kg",
                QuantityOnHand = -1m,
                AverageCost = 0m,
                ReorderLevel = 0m,
                Version = 1
            });

            negativeQtyException = await Assert.ThrowsAsync<DbUpdateException>(
                () => qtyContext.SaveChangesAsync());
        }

        // Act — المحاولة الثانية: إدراج متوسط تكلفة سالب في سياق ثانٍ منفصل.
        DbUpdateException negativeAvgException;
        await using (var avgContext = db.CreateDbContext())
        {
            avgContext.Products.Add(new Product
            {
                Code = "NEG-AVG",
                Name = "Negative Avg",
                Unit = "kg",
                QuantityOnHand = 0m,
                AverageCost = -0.01m,
                ReorderLevel = 0m,
                Version = 1
            });

            negativeAvgException = await Assert.ThrowsAsync<DbUpdateException>(
                () => avgContext.SaveChangesAsync());
        }

        // Assert — كلا الاستثناءين ناتجان عن قيد CHECK في SQLite (error code 19).
        var qtySqliteEx = Assert.IsType<SqliteException>(negativeQtyException.InnerException);
        Assert.Equal(19, qtySqliteEx.SqliteErrorCode);
        Assert.Contains("CHECK constraint failed", qtySqliteEx.Message, StringComparison.OrdinalIgnoreCase);

        var avgSqliteEx = Assert.IsType<SqliteException>(negativeAvgException.InnerException);
        Assert.Equal(19, avgSqliteEx.SqliteErrorCode);
        Assert.Contains("CHECK constraint failed", avgSqliteEx.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// يتحقق أن <c>EfUnitOfWork</c> يترجم مخالفة قيد التفرد <c>UNIQUE</c> على <c>Products.Code</c>
    /// إلى <see cref="ConflictException"/> عند تجاوز فحص الخدمة.
    /// </summary>
    [Fact]
    public async Task EfUnitOfWork_DuplicateProductCode_TranslatesSqliteUniqueConstraintToConflictException()
    {
        // Arrange — إدراج أول منتج بكود DUP-001 في قاعدة فارغة.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: false);
        await using (var firstHarness = db.CreateHarness())
        {
            await firstHarness.ProductRepository.AddAsync(new Product
            {
                Code = "DUP-001",
                Name = "First",
                Unit = "kg",
                Version = 1
            });
            await firstHarness.UnitOfWork.SaveChangesAsync();
        }

        // Act / Assert — إدراج كود مطابق مباشرةً عبر المستودع ووحدة العمل يجب أن يرمي ConflictException.
        await using var secondHarness = db.CreateHarness();
        await secondHarness.ProductRepository.AddAsync(new Product
        {
            Code = "DUP-001",
            Name = "Second",
            Unit = "kg",
            Version = 1
        });

        await Assert.ThrowsAsync<ConflictException>(() => secondHarness.UnitOfWork.SaveChangesAsync());
    }

    /// <summary>
    /// يتحقق أن <c>EfUnitOfWork</c> يترجم مخالفة قيد المفتاح الأجنبي <c>FOREIGN KEY</c>
    /// عند محاولة حذف منتج يمتلك حركات مباشرةً (تجاوزاً لفحص الخدمة) إلى <see cref="ConflictException"/>.
    /// </summary>
    [Fact]
    public async Task EfUnitOfWork_DeleteProductWithMovements_TranslatesSqliteForeignKeyConstraintToConflictException()
    {
        // Arrange — قاعدة مزروعة حيث يمتلك FLR-001 حركتين مسجلتين.
        await using var db = await TempSqliteDatabase.CreateAsync(seed: true);
        await using var harness = db.CreateHarness();
        var flour = await harness.ProductRepository.GetPagedAsync(
            new ProductQueryParameters { Search = "FLR-001" });
        var flrId = flour.Items.Single().Id;
        var trackedFlr = await harness.ProductRepository.GetByIdForUpdateAsync(flrId);
        Assert.NotNull(trackedFlr);

        // Act / Assert — حذف مباشر دون فحص HasMovementsAsync يفعّل قيد FOREIGN KEY (787) ويترجمه إلى ConflictException.
        harness.ProductRepository.Remove(trackedFlr);
        await Assert.ThrowsAsync<ConflictException>(() => harness.UnitOfWork.SaveChangesAsync());
    }
}
