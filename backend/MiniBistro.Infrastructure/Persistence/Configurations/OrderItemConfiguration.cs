// استيراد مكتبة EF Core واستخدام Fluent API لتكوين جدول تفاصيل الطلب والمفاتيح الأجنبية
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
// استيراد كيان OrderItem من طبقة Domain
using MiniBistro.Domain.Entities;

// تعريف نطاق الأسماء لإعدادات الكيانات داخل طبقة Infrastructure
namespace MiniBistro.Infrastructure.Persistence.Configurations;

// فئة إعداد مستقلة لتهيئة جدول OrderItems وفرض قيد Restrict لمنع حذف أي صنف مرتبط بطلب سابق
public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    // دالة التكوين التي يطبقها EF Core تلقائياً عند بناء نموذج قاعدة البيانات
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        // تحديد اسم الجدول الفعلي في قاعدة البيانات ليكون OrderItems
        builder.ToTable("OrderItems");

        // تعيين خاصية Id كمفتاح أساسي للجدول
        builder.HasKey(oi => oi.Id);

        // ضبط توليد قيمة المفتاح الأساسي تلقائياً عند إضافة سطر طلب جديد
        builder.Property(oi => oi.Id)
            .ValueGeneratedOnAdd();

        // ضبط المفتاح الأجنبي OrderId ليكون إلزامياً
        builder.Property(oi => oi.OrderId)
            .IsRequired();

        // ضبط المفتاح الأجنبي MenuItemId ليكون إلزامياً
        builder.Property(oi => oi.MenuItemId)
            .IsRequired();

        // ضبط عمود الكمية ليكون إلزامياً
        builder.Property(oi => oi.Quantity)
            .IsRequired();

        // ضبط عمود سعر الوحدة التاريخي ليكون إلزامياً وبدقة منزلتين عشريتين
        builder.Property(oi => oi.UnitPrice)
            .IsRequired()
            .HasPrecision(18, 2);

        // تجاهل الخاصية المحسوبة LineTotal حتى لا ينشئ EF Core لها عموداً مكرراً في قاعدة البيانات
        builder.Ignore(oi => oi.LineTotal);

        // تعريف علاقة Many-to-One مع MenuItem مع فرض Restrict لمنع حذف أي صنف مستخدم في طلب سابق (409 Conflict)
        builder.HasOne(oi => oi.MenuItem)
            .WithMany()
            .HasForeignKey(oi => oi.MenuItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}