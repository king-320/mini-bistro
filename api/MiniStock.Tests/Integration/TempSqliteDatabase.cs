using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using MiniStock.Application.Services;
using MiniStock.Infrastructure.Persistence;
using MiniStock.Infrastructure.Repositories;

namespace MiniStock.Tests.Integration;

/// <summary>
/// يدير ملف قاعدة بيانات SQLite مؤقتاً وفريداً لكل اختبار تكامل داخل <see cref="Path.GetTempPath"/>،
/// لضمان العزل الكامل بين الاختبارات وعدم لمس قاعدة بيانات التطبيق الفعلية (<c>ministock.db</c>).
/// يضمن التنظيف الآمن عبر تحرير حوض اتصالات الملف المؤقت فقط ثم حذف ملفات <c>.db</c> و <c>-wal</c> و <c>-shm</c>.
/// </summary>
public sealed class TempSqliteDatabase : IAsyncDisposable, IDisposable
{
    private bool _disposed;

    private TempSqliteDatabase(string databasePath)
    {
        DatabasePath = databasePath;
        ConnectionString = $"Data Source={databasePath};Default Timeout=5";
    }

    /// <summary>
    /// المسار الكامل لملف SQLite المؤقت داخل مجلد الملفات المؤقتة للنظام.
    /// </summary>
    public string DatabasePath { get; }

    /// <summary>
    /// سلسلة الاتصال المطابقة لإعداد الإنتاج مع مهلة انتظار 5 ثوانٍ لتصادم الكتابات المتزامنة.
    /// </summary>
    public string ConnectionString { get; }

    /// <summary>
    /// ينشئ كائن قاعدة مؤقتة جديدة تماماً دون تشغيل أي ترحيل أو زرع بعد،
    /// لاستخدامه في اختبار مسار التشغيل الأول الكامل لـ <see cref="DbInitializer.InitializeAsync"/>.
    /// </summary>
    /// <returns>قاعدة مؤقتة غير مهيّأة بعد.</returns>
    public static TempSqliteDatabase CreateUninitialized()
    {
        var path = Path.Combine(Path.GetTempPath(), $"ministock-test-{Guid.NewGuid():N}.db");
        return new TempSqliteDatabase(path);
    }

    /// <summary>
    /// ينشئ قاعدة SQLite مؤقتة ويهيّئ مخططها ووضع WAL؛
    /// عند <paramref name="seed"/> = <c>true</c> يستخدم <see cref="DbInitializer.InitializeAsync"/> (مع زرع 10 منتجات و17 حركة)،
    /// وعند <c>false</c> يطبّق الترحيلات ووضع WAL فقط لإبقاء الجداول فارغة لاختبارات معزولة دون تعديل <see cref="DbInitializer"/>.
    /// </summary>
    /// <param name="seed">تحديد ما إذا كان يجب زرع البيانات الأولية أم إبقاء الجداول فارغة.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>قاعدة مؤقتة مهيّأة وجاهزة للاستخدام.</returns>
    public static async Task<TempSqliteDatabase> CreateAsync(
        bool seed = false,
        CancellationToken cancellationToken = default)
    {
        var database = CreateUninitialized();

        try
        {
            if (seed)
            {
                await database.InitializeWithSeedAsync(cancellationToken);
            }
            else
            {
                await using var context = database.CreateDbContext();
                await context.Database.MigrateAsync(cancellationToken);
                await context.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", cancellationToken);
            }

            return database;
        }
        catch
        {
            await database.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// يستدعي <see cref="DbInitializer.InitializeAsync"/> الفعلي على سياق جديد لهذه القاعدة المؤقتة.
    /// </summary>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    public async Task InitializeWithSeedAsync(CancellationToken cancellationToken = default)
    {
        await using var context = CreateDbContext();
        await DbInitializer.InitializeAsync(context, NullLogger.Instance, cancellationToken);
    }

    /// <summary>
    /// ينشئ سياق <see cref="AppDbContext"/> جديداً ومستقلاً مربوطاً بملف SQLite المؤقت.
    /// </summary>
    /// <returns>سياق قاعدة بيانات جديد.</returns>
    public AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(ConnectionString)
            .Options;

        return new AppDbContext(options);
    }

    /// <summary>
    /// ينشئ حزمة خدمات كاملة (<see cref="TestServiceHarness"/>) بسياق <see cref="AppDbContext"/> جديد تماماً،
    /// للتحقق من البيانات المحفوظة فعلياً أو لمحاكاة طلبات متوازية مستقلة.
    /// </summary>
    /// <returns>حزمة خدمات مستقلة قابلة للتخلص منها عبر <c>await using</c>.</returns>
    public TestServiceHarness CreateHarness() => new(CreateDbContext());

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        ClearPoolAndDeleteFiles();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        Dispose();
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// يحرّر حوض اتصالات هذا الملف المؤقت تحديداً (دون استدعاء ClearAllPools لتجنب التأثير على اختبارات أخرى)
    /// ثم يحذف ملفات قاعدة البيانات الثلاثة إن وُجدت.
    /// </summary>
    private void ClearPoolAndDeleteFiles()
    {
        using (var poolHandle = new SqliteConnection(ConnectionString))
        {
            SqliteConnection.ClearPool(poolHandle);
        }

        var files = new[]
        {
            DatabasePath,
            $"{DatabasePath}-wal",
            $"{DatabasePath}-shm"
        };

        foreach (var file in files)
        {
            DeleteFileWithRetry(file);
        }
    }

    /// <summary>
    /// يحذف الملف بأمان مع محاولات قصيرة إضافية في حال تأخر نظام Windows لحظياً في فك مقبض الملف.
    /// </summary>
    private static void DeleteFileWithRetry(string path)
    {
        const int maxAttempts = 5;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            if (!File.Exists(path))
            {
                return;
            }

            try
            {
                File.Delete(path);
                return;
            }
            catch (IOException) when (attempt < maxAttempts)
            {
                Thread.Sleep(50 * attempt);
            }
            catch (UnauthorizedAccessException) when (attempt < maxAttempts)
            {
                Thread.Sleep(50 * attempt);
            }
        }
    }
}

/// <summary>
/// حزمة اختبار تمثل نطاقاً (Scope) مستقلاً يجمع سياق <see cref="AppDbContext"/> جديداً
/// مع المستودعات ووحدة العمل والخدمات الثلاث على نفس قاعدة SQLite المؤقتة.
/// </summary>
public sealed class TestServiceHarness : IAsyncDisposable, IDisposable
{
    /// <summary>
    /// يربط المستودعات ووحدة العمل والخدمات بالسياق الجديد المُمرّر.
    /// </summary>
    /// <param name="context">سياق قاعدة البيانات المستقل لهذا النطاق.</param>
    public TestServiceHarness(AppDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        Context = context;
        ProductRepository = new ProductRepository(context);
        StockMovementRepository = new StockMovementRepository(context);
        UnitOfWork = new EfUnitOfWork(context);
        ProductService = new ProductService(ProductRepository, StockMovementRepository, UnitOfWork);
        StockService = new StockService(ProductRepository, StockMovementRepository, UnitOfWork);
        ValuationService = new ValuationService(ProductRepository);
    }

    /// <summary>
    /// سياق قاعدة البيانات الخاص بهذا النطاق.
    /// </summary>
    public AppDbContext Context { get; }

    /// <summary>
    /// مستودع المنتجات المرتبط بالسياق الحالي.
    /// </summary>
    public ProductRepository ProductRepository { get; }

    /// <summary>
    /// مستودع حركات المخزون المرتبط بالسياق الحالي.
    /// </summary>
    public StockMovementRepository StockMovementRepository { get; }

    /// <summary>
    /// وحدة العمل المنفّذة لمعاملات BEGIN IMMEDIATE.
    /// </summary>
    public EfUnitOfWork UnitOfWork { get; }

    /// <summary>
    /// خدمة المنتجات.
    /// </summary>
    public ProductService ProductService { get; }

    /// <summary>
    /// خدمة عمليات المخزون.
    /// </summary>
    public StockService StockService { get; }

    /// <summary>
    /// خدمة تقرير التقييم المالي.
    /// </summary>
    public ValuationService ValuationService { get; }

    /// <inheritdoc />
    public void Dispose() => Context.Dispose();

    /// <inheritdoc />
    public ValueTask DisposeAsync() => Context.DisposeAsync();
}
