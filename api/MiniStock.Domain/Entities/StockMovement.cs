using MiniStock.Domain.Enums;

namespace MiniStock.Domain.Entities;

/// <summary>
/// يمثل حركة مخزنية مسجّلة على منتج (استلام أو صرف أو تسوية جرد).
/// يحتفظ السجل بتكلفة الوحدة لحظة تنفيذ الحركة لضمان دقة التتبع التاريخي والتقييم المالي.
/// </summary>
public class StockMovement
{
    /// <summary>
    /// المعرّف الأساسي الفريد للحركة المخزنية.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// المفتاح الأجنبي الذي يربط الحركة بالمنتج المعني.
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// نوع الحركة المخزنية (Receive للاستلام، Issue للصرف، Adjust للتسوية).
    /// </summary>
    public MovementType Type { get; set; }

    /// <summary>
    /// كمية الحركة الموقّعة حتى 3 منازل عشرية: موجبة (+) للاستلام، سالبة (-) للصرف، وفرق الجرد (counted - system) للتسوية.
    /// </summary>
    public decimal Quantity { get; set; }

    /// <summary>
    /// تكلفة الوحدة حتى 4 منازل عشرية: سعر الشراء الفعلي في الاستلام (Receive)، ومتوسط التكلفة الحالي للمنتج لحظة الصرف (Issue) أو التسوية (Adjust).
    /// </summary>
    public decimal UnitCost { get; set; }

    /// <summary>
    /// مرجع الفاتورة أو إذن الصرف المرتبط بالحركة (اختياري).
    /// </summary>
    public string? Reference { get; set; }

    /// <summary>
    /// سبب التسوية المخزنية. اختياري على مستوى الكيان، وإلزامي في طبقة الخدمة عند تنفيذ حركة Adjust.
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// تاريخ ووقت تسجيل الحركة بتوقيت UTC العالمي.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// خاصية التنقل إلى المنتج المرتبط بهذه الحركة.
    /// </summary>
    public Product Product { get; set; } = null!;
}
