using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniStock.Domain.Entities;

namespace MiniStock.Infrastructure.Persistence.Configurations;

/// <summary>
/// إعدادات Fluent API لكيان <see cref="StockMovement"/> في قاعدة بيانات SQLite.
/// تضبط تخزين نوع الحركة كنص مقروء، وقيد عدم سالبية التكلفة، وسياسة الحذف المقيّد، وفهرس تسريع السجل.
/// </summary>
public class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    /// <summary>
    /// يضبط اسم الجدول وقيد CHECK والمفتاح الأساسي والخصائص والعلاقة مع المنتج والفهرس المركّب.
    /// </summary>
    /// <param name="builder">أداة تهيئة كيان <see cref="StockMovement"/>.</param>
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        // نفرض عدم سالبية UnitCost فقط باستخدام CAST(... AS REAL) لتجنب خطأ المقارنة النصية في SQLite.
        // ممنوع وضع قيد CHECK >= 0 على Quantity لأن كمية الحركة موقّعة: موجبة (+) للاستلام، سالبة (-) للصرف،
        // وفرق الجرد (counted - system) للتسوية والذي قد يكون موجباً أو سالباً.
        builder.ToTable("StockMovements", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_StockMovements_UnitCost_NonNegative",
                "CAST(\"UnitCost\" AS REAL) >= 0");
        });

        // المفتاح الأساسي لجدول الحركات.
        builder.HasKey(sm => sm.Id);

        // تخزين MovementType كنص مقروء ("Receive", "Issue", "Adjust") لتسهيل القراءة والتدقيق في قاعدة البيانات.
        builder.Property(sm => sm.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        // كمية الحركة الموقّعة حتى 3 منازل عشرية (تقبل الموجب والسالب).
        builder.Property(sm => sm.Quantity)
            .IsRequired()
            .HasPrecision(18, 3);

        // تكلفة الوحدة وقت الحركة حتى 4 منازل عشرية.
        builder.Property(sm => sm.UnitCost)
            .IsRequired()
            .HasPrecision(18, 4);

        // مرجع الفاتورة أو إذن الصرف (اختياري).
        builder.Property(sm => sm.Reference)
            .HasMaxLength(100);

        // سبب التسوية (اختياري في قاعدة البيانات، وإلزامي في طبقة الخدمة عند تنفيذ حركة Adjust).
        builder.Property(sm => sm.Reason)
            .HasMaxLength(250);

        // تاريخ ووقت تسجيل الحركة بتوقيت UTC العالمي.
        builder.Property(sm => sm.CreatedAt)
            .IsRequired();

        // علاقة واحد إلى متعدد مع Product مع منع الحذف المتسلسل (Restrict)؛
        // لحماية السجل ومنع حذف أي منتج له حركات على مستوى قاعدة البيانات أيضاً، مساندةً لقاعدة 409 Conflict.
        builder.HasOne(sm => sm.Product)
            .WithMany(p => p.Movements)
            .HasForeignKey(sm => sm.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // فهرس مركّب لتسريع استعلام سجل حركات المنتج (GET /api/products/{id}/movements)
        // المرتّب من الأحدث للأقدم دون الحاجة لمسح الجدول كاملاً.
        builder.HasIndex(sm => new { sm.ProductId, sm.CreatedAt, sm.Id });
    }
}
