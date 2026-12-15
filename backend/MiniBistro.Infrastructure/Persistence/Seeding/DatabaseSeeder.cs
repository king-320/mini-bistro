// استيراد مكتبة EF Core لاستخدام دوال الترحيل والاستعلام غير المتزامنة مثل MigrateAsync و AnyAsync
using Microsoft.EntityFrameworkCore;
// استيراد كيان MenuItem لإنشاء أصناف القائمة الأولية عبر مُنشئ Domain المحمي
using MiniBistro.Domain.Entities;
// استيراد تعداد MenuCategory لتصنيف الأصناف بين طعام ومشروبات
using MiniBistro.Domain.Enums;

// تعريف نطاق الأسماء لمكونات البذر الأولي للبيانات داخل طبقة Infrastructure
namespace MiniBistro.Infrastructure.Persistence.Seeding;

// فئة ساكنة مسؤولة عن تطبيق ترحيلات قاعدة البيانات وتعبئة الأصناف الأولية بشكل آمن وغير مكرر
public static class DatabaseSeeder
{
    // دالة غير متزامنة تُستدعى عند بدء تشغيل التطبيق لتحديث مخطط قاعدة البيانات وتعبئتها بالبيانات الأولية
    public static async Task SeedAsync(ApplicationDbContext context, CancellationToken cancellationToken = default)
    {
        // التحقق من أن سياق قاعدة البيانات الممرر ليس null لتجنب أخطاء التهيئة
        ArgumentNullException.ThrowIfNull(context);

        // إنشاء قاعدة بيانات SQLite إن لم تكن موجودة وتطبيق جميع الترحيلات (Migrations) المسجلة بأسلوب فرق العمل
        await context.Database.MigrateAsync(cancellationToken);

        // فحص ما إذا كان جدول MenuItems يحتوي مسبقاً على أي أصناف لمنع تكرار البيانات عند إعادة تشغيل التطبيق
        if (await context.MenuItems.AnyAsync(cancellationToken))
        {
            // الخروج فوراً لأن قاعدة البيانات مُعبأة مسبقاً (تحقيق مبدأ Idempotency)
            return;
        }

        // تجهيز قائمة تضم 12 صنفاً متنوعاً بين الطعام والمشروبات بأسعار معيارية متدرجة لاختبار قواعد التسعير والترقيم
        var initialMenuItems = new List<MenuItem>
        {
            // إضافة 7 أصناف طعام (Food) بأسعار واقعية متدرجة لتسهيل اختبار حالات الخصم (أقل من 500، 500، وأكثر من 1000)
            new("Classic Beef Burger", MenuCategory.Food, 180.00m, isAvailable: true),
            new("Grilled Chicken Sandwich", MenuCategory.Food, 150.00m, isAvailable: true),
            new("Margherita Pizza", MenuCategory.Food, 220.00m, isAvailable: true),
            new("Chicken Alfredo Pasta", MenuCategory.Food, 240.00m, isAvailable: true),
            new("Caesar Salad", MenuCategory.Food, 110.00m, isAvailable: true),
            new("Crispy French Fries", MenuCategory.Food, 65.00m, isAvailable: true),
            new("Ribeye Steak Platter", MenuCategory.Food, 450.00m, isAvailable: false),

            // إضافة 5 أصناف مشروبات (Drink) للتحقق من استثناء المشروبات من الخصم واختبار الترقيم (12 صنف = صفحتان)
            new("Fresh Orange Juice", MenuCategory.Drink, 55.00m, isAvailable: true),
            new("Iced Caramel Latte", MenuCategory.Drink, 75.00m, isAvailable: true),
            new("Mint Lemonade", MenuCategory.Drink, 50.00m, isAvailable: true),
            new("Espresso Double Shot", MenuCategory.Drink, 45.00m, isAvailable: true),
            new("Sparkling Mineral Water", MenuCategory.Drink, 25.00m, isAvailable: true)
        };

        // إضافة جميع الأصناف الأولية دفعة واحدة إلى سياق EF Core
        await context.MenuItems.AddRangeAsync(initialMenuItems, cancellationToken);

        // حفظ الأصناف الأولية في قاعدة بيانات SQLite فعلياً
        await context.SaveChangesAsync(cancellationToken);
    }
}