// استيراد واجهة IServiceCollection لتسجيل خدمات طبقة Application في حاوية الاعتماديات
using Microsoft.Extensions.DependencyInjection;
// استيراد واجهات الخدمات لتسجيلها مع تنفيذاتها الفعلية
using MiniBistro.Application.Interfaces.Services;
// استيراد محرك التسعير وواجهته لتسجيلهما في الحاوية
using MiniBistro.Application.Pricing;
// استيراد تنفيذات الخدمات الفعلية (MenuService و OrderService)
using MiniBistro.Application.Services;

// تعريف نطاق الأسماء الجذري لطبقة Application لتسهيل استدعاء AddApplication في طبقة API
namespace MiniBistro.Application;

// فئة ساكنة توفر دالة توسعة (Extension Method) لتسجيل جميع خدمات طبقة Application بشكل معزول ومنظم
public static class DependencyInjection
{
    // دالة توسعة تُستدعى في Program.cs لربط واجهات Application بتنفيذاتها دون كشف التفاصيل الداخلية
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // تسجيل محرك التسعير كـ Singleton لأنه عديم الحالة (Stateless) ولا يحتفظ بأي بيانات بين الطلبات
        services.AddSingleton<IPricingCalculator, PricingCalculator>();

        // تسجيل خدمة القائمة كـ Scoped لإنشاء نسخة مستقلة لكل طلب HTTP متوافقة مع دورة حياة DbContext
        services.AddScoped<IMenuService, MenuService>();

        // تسجيل خدمة الطلبات كـ Scoped لإنشاء نسخة مستقلة لكل طلب HTTP
        services.AddScoped<IOrderService, OrderService>();

        // إرجاع مجموعة الخدمات لدعم التسلسل الانسيابي (Method Chaining) في Program.cs
        return services;
    }
}