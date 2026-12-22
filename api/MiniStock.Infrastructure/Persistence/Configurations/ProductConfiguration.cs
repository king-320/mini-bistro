using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniStock.Domain.Entities;

namespace MiniStock.Infrastructure.Persistence.Configurations;

/// <summary>
/// إعدادات Fluent API لكيان <see cref="Product"/> في قاعدة بيانات SQLite.
/// تفرض تفرد كود المنتج، ودقة المنازل العشرية، ورمز التزامن، وقيود عدم السالبية على مستوى قاعدة البيانات.
/// </summary>
public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    /// <summary>
    /// يضبط اسم الجدول وقيود CHECK والمفتاح الأساسي والخصائص والفهارس لجدول المنتجات.
    /// </summary>
    /// <param name="builder">أداة تهيئة كيان <see cref="Product"/>.</param>
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        // نستخدم CAST(... AS REAL) >= 0 لأن EF Core مع SQLite يخزّن decimal كنص TEXT؛
        // وفي SQLite تُعامل مقارنة النص بالصفر مثل '-5.0' >= 0 بشكل خاطئ (true) دون التحويل العددي.
        builder.ToTable("Products", tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_Products_QuantityOnHand_NonNegative",
                "CAST(\"QuantityOnHand\" AS REAL) >= 0");

            tableBuilder.HasCheckConstraint(
                "CK_Products_ReorderLevel_NonNegative",
                "CAST(\"ReorderLevel\" AS REAL) >= 0");

            tableBuilder.HasCheckConstraint(
                "CK_Products_AverageCost_NonNegative",
                "CAST(\"AverageCost\" AS REAL) >= 0");
        });

        // المفتاح الأساسي للجدول.
        builder.HasKey(p => p.Id);

        // كود المنتج إلزامي بحد أقصى 50 حرفاً ومقيّد بفهرس فريد لفرض عدم التكرار (ودعم استجابة 409 Conflict).
        builder.Property(p => p.Code)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(p => p.Code)
            .IsUnique();

        // اسم المنتج إلزامي بحد أقصى 150 حرفاً.
        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(150);

        // وحدة القياس (مثل kg أو L أو piece) إلزامية بحد أقصى 30 حرفاً.
        builder.Property(p => p.Unit)
            .IsRequired()
            .HasMaxLength(30);

        // حد إعادة الطلب حتى 3 منازل عشرية لتطابق قواعد دقة الكميات.
        builder.Property(p => p.ReorderLevel)
            .IsRequired()
            .HasPrecision(18, 3);

        // الكمية المتاحة حالياً حتى 3 منازل عشرية (ولا تقل عن صفر بقيد CHECK أعلاه).
        builder.Property(p => p.QuantityOnHand)
            .IsRequired()
            .HasPrecision(18, 3);

        // متوسط التكلفة المرجّح حتى 4 منازل عشرية وفق قاعدة التكلفة رقم 1.
        builder.Property(p => p.AverageCost)
            .IsRequired()
            .HasPrecision(18, 4);

        // رمز التزامن المتفائل (Optimistic Concurrency Token) المتوافق مع SQLite.
        // يُترك بدون HasDefaultValue(1) حتى يعتمد EF Core على التهيئة الافتراضية (= 1) في كيان Product مباشرةً
        // ويتفادى أي تعارض بين القيمة الافتراضية في قاعدة البيانات وتتبع قيمة Concurrency Token.
        builder.Property(p => p.Version)
            .IsRequired()
            .IsConcurrencyToken();
    }
}
