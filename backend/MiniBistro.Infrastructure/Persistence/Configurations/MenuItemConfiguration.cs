// استيراد مكتبة EF Core واستخدام Fluent API لتكوين الجدول والأعمدة
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
// استيراد كيان MenuItem من طبقة Domain للوصول لخصائصه وثوابته (MaxNameLength)
using MiniBistro.Domain.Entities;

// تعريف نطاق الأسماء لإعدادات الكيانات داخل طبقة Infrastructure
namespace MiniBistro.Infrastructure.Persistence.Configurations;

// فئة إعداد مستقلة لتهيئة جدول MenuItems وقيوده في قاعدة البيانات باستخدام Fluent API
public class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    // دالة التكوين التي يطبقها EF Core تلقائياً عند بناء نموذج قاعدة البيانات
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        // تحديد اسم الجدول الفعلي في قاعدة البيانات ليكون MenuItems
        builder.ToTable("MenuItems");

        // تعيين خاصية Id كمفتاح أساسي (Primary Key) للجدول
        builder.HasKey(m => m.Id);

        // ضبط توليد قيمة المفتاح الأساسي تلقائياً بواسطة قاعدة البيانات عند إضافة صنف جديد
        builder.Property(m => m.Id)
            .ValueGeneratedOnAdd();

        // ضبط عمود الاسم ليكون إلزامياً وبحد أقصى مطابق تماماً لثابت Domain (100 حرف)
        builder.Property(m => m.Name)
            .IsRequired()
            .HasMaxLength(MenuItem.MaxNameLength);

        // ضبط عمود التصنيف ليُحفظ كنص مقروء ("Food" أو "Drink") في قاعدة البيانات مع حد أقصى 20 حرفاً
        builder.Property(m => m.Category)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        // ضبط عمود السعر ليكون إلزامياً وبدقة مالية (18 رقماً إجمالياً ومنزلتين عشريتين)
        builder.Property(m => m.Price)
            .IsRequired()
            .HasPrecision(18, 2);

        // ضبط عمود حالة التوفر ليكون إلزامياً في قاعدة البيانات
        builder.Property(m => m.IsAvailable)
            .IsRequired();

        // إضافة فهرس على عمود التصنيف لتسريع استعلامات الفلترة حسب الفئة (Food / Drink)
        builder.HasIndex(m => m.Category);

        // إضافة فهرس على عمود الاسم لتسريع عمليات البحث في قائمة الطعام
        builder.HasIndex(m => m.Name);
    }
}