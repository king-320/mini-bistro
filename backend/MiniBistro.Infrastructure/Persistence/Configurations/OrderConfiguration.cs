// استيراد مكتبة EF Core واستخدام Fluent API لتكوين جدول الطلبات وعلاقته بالعناصر
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
// استيراد كيان Order من طبقة Domain
using MiniBistro.Domain.Entities;

// تعريف نطاق الأسماء لإعدادات الكيانات داخل طبقة Infrastructure
namespace MiniBistro.Infrastructure.Persistence.Configurations;

// فئة إعداد مستقلة لتهيئة جدول Orders وضبط ربط الحقل الخلفي _items وحالة التسعير IsPriced
public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    // دالة التكوين التي يطبقها EF Core تلقائياً عند بناء نموذج قاعدة البيانات
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        // تحديد اسم الجدول الفعلي في قاعدة البيانات ليكون Orders
        builder.ToTable("Orders");

        // تعيين خاصية Id كمفتاح أساسي للجدول
        builder.HasKey(o => o.Id);

        // ضبط توليد قيمة المفتاح الأساسي تلقائياً عند حفظ طلب جديد
        builder.Property(o => o.Id)
            .ValueGeneratedOnAdd();

        // ضبط عمود وقت إنشاء الطلب ليكون إلزامياً
        builder.Property(o => o.CreatedAt)
            .IsRequired();

        // ضبط عمود المجموع الفرعي ليكون إلزامياً وبدقة منزلتين عشريتين
        builder.Property(o => o.Subtotal)
            .IsRequired()
            .HasPrecision(18, 2);

        // ضبط عمود قيمة الخصم ليكون إلزامياً وبدقة منزلتين عشريتين
        builder.Property(o => o.Discount)
            .IsRequired()
            .HasPrecision(18, 2);

        // ضبط عمود الإجمالي النهائي ليكون إلزامياً وبدقة منزلتين عشريتين
        builder.Property(o => o.Total)
            .IsRequired()
            .HasPrecision(18, 2);

        // ضبط عمود IsPriced ليُحفظ في قاعدة البيانات حتى يظل الطلب مقفلاً ضد التعديل بعد إعادة تحميله
        builder.Property(o => o.IsPriced)
            .IsRequired();

        // تعريف علاقة One-to-Many أولاً بين الطلب وعناصره بمفتاح أجنبي OrderId وحذف متتالي للأسطر عند حذف الطلب
        builder.HasMany(o => o.Items)
            .WithOne(oi => oi.Order)
            .HasForeignKey(oi => oi.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // التصريح الصريح بربط الخاصية بالحقل الخلفي _items واستخدام وضع Field لحماية التغليف
        builder.Navigation(o => o.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // إضافة فهرس على تاريخ الإنشاء لتسريع ترتيب الطلبات من الأحدث إلى الأقدم في شاشة الطلبات
        builder.HasIndex(o => o.CreatedAt);
    }
}