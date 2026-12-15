// استيراد مكتبة EF Core الأساسية لاستخدام DbContext و DbSet و ModelBuilder
using Microsoft.EntityFrameworkCore;
// استيراد كيانات النطاق من طبقة Domain لتعريف الجداول المرتبطة بها
using MiniBistro.Domain.Entities;

// تعريف نطاق الأسماء لطبقة التخزين داخل MiniBistro.Infrastructure
namespace MiniBistro.Infrastructure.Persistence;

// تعريف سياق قاعدة البيانات الرئيسي للتطبيق الذي يدير الاتصال والجداول وتطبيق إعدادات الكيانات
public class ApplicationDbContext : DbContext
{
    // مُنشئ يستقبل خيارات الاتصال والإعداد (مثل مسار ملف SQLite) ويمررها للفئة الأب DbContext
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    // تمثيل جدول أصناف القائمة (MenuItems) في قاعدة البيانات لإجراء الاستعلامات والإضافة والتعديل والحذف
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();

    // تمثيل جدول الطلبات الرئيسية (Orders) في قاعدة البيانات
    public DbSet<Order> Orders => Set<Order>();

    // تمثيل جدول تفاصيل أسطر الطلبات (OrderItems) في قاعدة البيانات
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    // دالة تهيئة نموذج قاعدة البيانات؛ تُستدعى لربط الكيانات بالجداول وتطبيق القيود والعلاقات
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // استدعاء التنفيذ الأساسي في DbContext لضمان اكتمال التهيئة الافتراضية
        base.OnModelCreating(modelBuilder);

        // اكتشاف وتطبيق جميع ملفات IEntityTypeConfiguration تلقائياً من مشروع Infrastructure دون تكديس الكود هنا
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}