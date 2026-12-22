using MiniStock.Application.DTOs.Products;

namespace MiniStock.Application.DTOs.Stock;

/// <summary>
/// نموذج استجابة حركة مخزنية واحدة في سجل الحركات (<c>GET /api/products/{id}/movements</c>)
/// وضمن ردود عمليات الاستلام والصرف والتسوية.
/// </summary>
/// <param name="Id">المعرّف الأساسي للحركة.</param>
/// <param name="ProductId">معرّف المنتج المرتبط بالحركة.</param>
/// <param name="ProductCode">كود المنتج لتسهيل العرض المباشر دون طلب إضافي.</param>
/// <param name="ProductName">اسم المنتج لتسهيل العرض المباشر دون طلب إضافي.</param>
/// <param name="Type">نوع الحركة كنص مقروء (<c>"Receive"</c> أو <c>"Issue"</c> أو <c>"Adjust"</c>) بدلاً من رقم Enum.</param>
/// <param name="Quantity">الكمية الموقّعة للحركة: موجبة (+) للاستلام، سالبة (-) للصرف، وفرق الجرد للتسوية.</param>
/// <param name="UnitCost">تكلفة الوحدة المسجّلة وقت تنفيذ الحركة حتى 4 منازل عشرية.</param>
/// <param name="Reference">مرجع الفاتورة أو إذن الصرف (إن وُجد).</param>
/// <param name="Reason">سبب التسوية المخزنية (إن وُجد).</param>
/// <param name="CreatedAt">تاريخ ووقت تسجيل الحركة بتوقيت UTC.</param>
public sealed record StockMovementDto(
    int Id,
    int ProductId,
    string ProductCode,
    string ProductName,
    string Type,
    decimal Quantity,
    decimal UnitCost,
    string? Reference,
    string? Reason,
    DateTime CreatedAt);

/// <summary>
/// نموذج استجابة تنفيذ مستند استلام أو صرف كامل (<c>POST /api/stock/receive</c> و <c>POST /api/stock/issue</c>).
/// يتيح للواجهة الأمامية استعراض الحركات المسجّلة وتحديث أرصدة المنتجات المتأثرة فوراً دون إعادة جلب القائمة.
/// </summary>
/// <param name="Operation">اسم العملية المنفّذة (<c>"Receive"</c> أو <c>"Issue"</c>).</param>
/// <param name="Reference">مرجع المستند المطبّع (إن وُجد).</param>
/// <param name="Movements">قائمة الحركات التي أُنشئت لسطور المستند بالترتيب.</param>
/// <param name="UpdatedProducts">الأرصدة النهائية المحدّثة لكل منتج فريد ظهر في المستند.</param>
public sealed record StockDocumentResultDto(
    string Operation,
    string? Reference,
    IReadOnlyList<StockMovementDto> Movements,
    IReadOnlyList<ProductDto> UpdatedProducts);

/// <summary>
/// نموذج استجابة تنفيذ تسوية جرد فعلي (<c>POST /api/stock/adjust</c>).
/// يتيح للواجهة الأمامية تحديث صف المنتج مباشرةً فور إغلاق نافذة الجرد.
/// </summary>
/// <param name="Product">بيانات المنتج بعد تطبيق التسوية.</param>
/// <param name="Movement">سجل حركة التسوية الذي أُنشئ بالفرق.</param>
public sealed record StockAdjustResultDto(
    ProductDto Product,
    StockMovementDto Movement);
