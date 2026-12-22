namespace MiniStock.Domain.Costing;

/// <summary>
/// استثناء نطاق يُرمى عند محاولة صرف كمية أكبر من الرصيد المتاح حالياً في المخزن.
/// يبقى هذا الاستثناء معزولاً تماماً عن طبقة HTTP وتُحوّله الطبقات العليا إلى استجابة تعارض مناسبة.
/// </summary>
public sealed class InsufficientStockException : InvalidOperationException
{
    /// <summary>
    /// ينشئ استثناء نقص الرصيد مع حفظ الكمية المتاحة والكمية المطلوبة لغايات التسجيل وبناء رسالة الخطأ.
    /// </summary>
    /// <param name="availableQuantity">الكمية المتاحة فعلياً في المخزن قبل الصرف.</param>
    /// <param name="requestedQuantity">الكمية المطلوب صرفها.</param>
    public InsufficientStockException(decimal availableQuantity, decimal requestedQuantity)
        : base($"الكمية المتاحة ({availableQuantity}) غير كافية لصرف الكمية المطلوبة ({requestedQuantity}).")
    {
        AvailableQuantity = availableQuantity;
        RequestedQuantity = requestedQuantity;
    }

    /// <summary>
    /// الكمية المتاحة فعلياً في المخزن لحظة رفض العملية.
    /// </summary>
    public decimal AvailableQuantity { get; }

    /// <summary>
    /// الكمية التي طُلب صرفها وتجاوزت الرصيد المتاح.
    /// </summary>
    public decimal RequestedQuantity { get; }
}

/// <summary>
/// استثناء نطاق يُرمى عند محاولة تنفيذ تسوية جرد (Adjust) لا ينتج عنها أي فرق عن الرصيد المسجّل في النظام.
/// يبقى هذا الاستثناء معزولاً تماماً عن طبقة HTTP وتُحوّله الطبقات العليا إلى استجابة خطأ تحقق مناسبة.
/// </summary>
public sealed class ZeroAdjustmentException : InvalidOperationException
{
    /// <summary>
    /// ينشئ استثناء التسوية الصفرية مع حفظ رصيد النظام الحالي الذي طابق الكمية المجردة.
    /// </summary>
    /// <param name="systemQuantity">الكمية المسجّلة في النظام لحظة محاولة التسوية.</param>
    public ZeroAdjustmentException(decimal systemQuantity)
        : base($"الكمية المجردة تطابق رصيد النظام الحالي ({systemQuantity})؛ لا يوجد فرق لتنفيذ التسوية.")
    {
        SystemQuantity = systemQuantity;
    }

    /// <summary>
    /// الكمية المسجّلة في النظام التي ساوت الكمية المجردة.
    /// </summary>
    public decimal SystemQuantity { get; }
}
