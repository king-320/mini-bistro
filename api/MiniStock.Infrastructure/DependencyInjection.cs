using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MiniStock.Application.Interfaces;
using MiniStock.Infrastructure.Persistence;
using MiniStock.Infrastructure.Repositories;

namespace MiniStock.Infrastructure;

/// <summary>
/// نقطة التسجيل المركزية لخدمات البنية التحتية (قاعدة البيانات والمستودعات) في حاوية حقن الاعتماديات (DI).
/// يُبقي هذا الكلاس طبقة API معزولة تماماً عن تفاصيل <see cref="AppDbContext"/> ومزوّد SQLite.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// يسجّل خدمات طبقة <c>MiniStock.Infrastructure</c> وعلى رأسها <see cref="AppDbContext"/> مع مزوّد SQLite.
    /// جرى تمرير <paramref name="connectionString"/> مباشرةً للحفاظ على صفر حزم NuGet إضافية داخل هذه الطبقة.
    /// </summary>
    /// <param name="services">مجموعة الخدمات التي تُبنى بها حاوية DI في التطبيق.</param>
    /// <param name="connectionString">سلسلة اتصال SQLite المقروءة من <c>ConnectionStrings:DefaultConnection</c>.</param>
    /// <returns>نفس كائن <see cref="IServiceCollection"/> لدعم استدعاءات الربط المتسلسل.</returns>
    /// <exception cref="InvalidOperationException">تُرمى إذا كانت سلسلة الاتصال مفقودة أو فارغة أو مكوّنة من مسافات فقط.</exception>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string? connectionString)
    {
        // نتحقق مبكراً من وجود سلسلة الاتصال لتجنب أخطاء غامضة وقت أول استعلام على قاعدة البيانات.
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "سلسلة الاتصال 'ConnectionStrings:DefaultConnection' غير معرّفة أو فارغة.");
        }

        // تسجيل سياق قاعدة البيانات مع SQLite (يتضمن Default Timeout=5 لمنح SQLite مهلة انتظار 5 ثوانٍ عند التزامن).
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(connectionString));

        // تسجيل المستودعات ووحدة العمل بنطاق Scoped ليتشاركوا نفس مثيل AppDbContext داخل كل طلب.
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IStockMovementRepository, StockMovementRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        return services;
    }

    /// <summary>
    /// ينشئ نطاق خدمات (Async Scope) ويستدعي <see cref="DbInitializer.InitializeAsync"/> لتهيئة قاعدة البيانات
    /// وتطبيق الترحيلات المعلّقة وتفعيل وضع WAL وزرع البيانات الأولية عند التشغيل الأول فقط.
    /// </summary>
    /// <param name="serviceProvider">مزوّد الخدمات الرئيسي للتطبيق.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    public static async Task InitializeDatabaseAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        await using var scope = serviceProvider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger(nameof(DbInitializer));

        await DbInitializer.InitializeAsync(context, logger, cancellationToken);
    }
}
