using Microsoft.EntityFrameworkCore;
using MiniStock.Domain.Entities;

namespace MiniStock.Infrastructure.Persistence;

/// <summary>
/// سياق قاعدة البيانات الرئيسي لتطبيق Mini Stock باستخدام Entity Framework Core و SQLite.
/// يتولى تمثيل الجداول وتطبيق جميع إعدادات Fluent API المعرّفة داخل طبقة Infrastructure تلقائياً.
/// </summary>
public class AppDbContext : DbContext
{
    /// <summary>
    /// ينشئ سياق قاعدة البيانات مع خيارات الاتصال والمزوّد المحقونة عبر Dependency Injection.
    /// </summary>
    /// <param name="options">خيارات تهيئة EF Core الخاصة بسياق <see cref="AppDbContext"/>.</param>
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// جدول المنتجات والخامات المخزّنة في مطبخ المطعم.
    /// </summary>
    public DbSet<Product> Products => Set<Product>();

    /// <summary>
    /// جدول حركات المخزون التاريخية (الاستلام، الصرف، والتسوية).
    /// </summary>
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    /// <summary>
    /// يضبط المخطط العلائقي والقيود والفهارس بتطبيق كل ملفات <c>IEntityTypeConfiguration&lt;T&gt;</c>
    /// الموجودة ضمن Assembly طبقة Infrastructure تلقائياً.
    /// </summary>
    /// <param name="modelBuilder">منشئ نموذج EF Core المستخدم لتهيئة الكيانات والقيود.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
