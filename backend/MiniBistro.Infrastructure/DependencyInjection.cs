// استيراد مكتبة EF Core لتهيئة ApplicationDbContext باستخدام مزود SQLite
using Microsoft.EntityFrameworkCore;
// استيراد واجهة IServiceCollection لتسجيل خدمات طبقة Infrastructure في حاوية الاعتماديات
using Microsoft.Extensions.DependencyInjection;
// استيراد واجهات المستودعات من طبقة Application لربطها بتنفيذاتها الفعلية
using MiniBistro.Application.Interfaces.Repositories;
// استيراد سياق قاعدة البيانات ApplicationDbContext
using MiniBistro.Infrastructure.Persistence;
// استيراد تنفيذات المستودعات الفعلية (MenuItemRepository و OrderRepository)
using MiniBistro.Infrastructure.Repositories;

// تعريف نطاق الأسماء الجذري لطبقة Infrastructure لتسهيل استدعاء AddInfrastructure في طبقة API
namespace MiniBistro.Infrastructure;

// فئة ساكنة توفر دالة توسعة (Extension Method) لتسجيل قاعدة البيانات والمستودعات بشكل معزول ومنظم
public static class DependencyInjection
{
    // دالة توسعة تُستدعى في Program.cs لتهيئة SQLite وتسجيل المستودعات بعمر Scoped دون كشف التفاصيل الداخلية
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        // التحقق من أن سلسلة الاتصال الممررة ليست فارغة لتجنب فشل الاتصال بقاعدة البيانات عند التشغيل
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        // تسجيل ApplicationDbContext بعمر Scoped الافتراضي وربطه بمحرك SQLite عبر سلسلة الاتصال المحددة
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlite(connectionString));

        // تسجيل مستودع أصناف القائمة بعمر Scoped ليتوافق مع دورة حياة DbContext في كل طلب HTTP
        services.AddScoped<IMenuItemRepository, MenuItemRepository>();

        // تسجيل مستودع الطلبات بعمر Scoped ليتوافق مع دورة حياة DbContext في كل طلب HTTP
        services.AddScoped<IOrderRepository, OrderRepository>();

        // إرجاع مجموعة الخدمات لدعم التسلسل الانسيابي (Method Chaining) في Program.cs
        return services;
    }
}