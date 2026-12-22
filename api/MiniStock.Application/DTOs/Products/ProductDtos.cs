using MiniStock.Application.Common.Models;

namespace MiniStock.Application.DTOs.Products;

/// <summary>
/// نموذج استجابة بيانات المنتج المستخدم في قوائم العرض والإنشاء والتعديل.
/// يُخفي حقل <c>Version</c> الداخلي الخاص بالتزامن المتفائل حتى لا يتسرب إلى الواجهة الأمامية.
/// </summary>
/// <param name="Id">المعرّف الأساسي للمنتج.</param>
/// <param name="Code">الكود الفريد للمنتج.</param>
/// <param name="Name">اسم المنتج أو الخامة.</param>
/// <param name="Unit">وحدة القياس (مثل kg أو L أو piece).</param>
/// <param name="ReorderLevel">حد إعادة الطلب حتى 3 منازل عشرية.</param>
/// <param name="QuantityOnHand">الكمية المتاحة حالياً في المخزن حتى 3 منازل عشرية.</param>
/// <param name="AverageCost">متوسط التكلفة المرجّح الحالي حتى 4 منازل عشرية.</param>
/// <param name="IsLowStock">
/// مؤشر مشتق يساوي <c>true</c> عندما تكون <c>QuantityOnHand &lt;= ReorderLevel</c>،
/// لتوحيد منطق شارة المخزون المنخفض مع فلتر <c>lowStockOnly</c> بين الخادم والواجهة.
/// </param>
public sealed record ProductDto(
    int Id,
    string Code,
    string Name,
    string Unit,
    decimal ReorderLevel,
    decimal QuantityOnHand,
    decimal AverageCost,
    bool IsLowStock);

/// <summary>
/// معاملات البحث والفلترة والترقيم لطلب استعراض المنتجات (<c>GET /api/products</c>).
/// يعتمد خصائص <c>init</c> لتوافق مثالي مع الربط عبر <c>[FromQuery]</c> دون قابلية للتعديل بعد الربط.
/// </summary>
public sealed record ProductQueryParameters
{
    /// <summary>
    /// نص البحث الاختياري في اسم المنتج أو كوده (غير حساس لحالة الأحرف).
    /// </summary>
    public string? Search { get; init; }

    /// <summary>
    /// عند تفعيله (<c>true</c>) تُعاد المنتجات منخفضة المخزون فقط (<c>QuantityOnHand &lt;= ReorderLevel</c>).
    /// </summary>
    public bool LowStockOnly { get; init; }

    /// <summary>
    /// رقم الصفحة المطلوبة (يُطبَّع تلقائياً عبر <see cref="PaginationDefaults.Normalize"/>).
    /// </summary>
    public int Page { get; init; } = PaginationDefaults.DefaultPage;

    /// <summary>
    /// عدد العناصر في الصفحة (يُطبَّع تلقائياً عبر <see cref="PaginationDefaults.Normalize"/> بحد أقصى 100).
    /// </summary>
    public int PageSize { get; init; } = PaginationDefaults.DefaultPageSize;
}
