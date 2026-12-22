namespace MiniStock.Application.DTOs.Stock;

/// <summary>
/// يمثل سطراً واحداً داخل مستند استلام مشتريات (<c>POST /api/stock/receive</c>).
/// </summary>
public sealed record ReceiveStockLineRequest
{
    /// <summary>
    /// معرّف المنتج المستلم (القيمة الافتراضية <c>0</c> مرفوضة تلقائياً في التحقق).
    /// </summary>
    public int ProductId { get; init; }

    /// <summary>
    /// الكمية المستلمة حتى 3 منازل عشرية (يجب أن تكون أكبر من الصفر، لذا يُرفض <c>0m</c> في التحقق).
    /// </summary>
    public decimal Quantity { get; init; }

    /// <summary>
    /// تكلفة وحدة الشراء حتى 4 منازل عشرية (يجب أن تكون أكبر من الصفر، لذا يُرفض <c>0m</c> في التحقق).
    /// </summary>
    public decimal UnitCost { get; init; }
}

/// <summary>
/// طلب تسجيل مستند استلام مشتريات كامل بنمط الكل أو لا شيء (<c>POST /api/stock/receive</c>).
/// </summary>
public sealed record ReceiveStockRequest
{
    /// <summary>
    /// مرجع الفاتورة أو أمر الشراء (اختياري).
    /// </summary>
    public string? Reference { get; init; }

    /// <summary>
    /// قائمة سطور الاستلام. معرّفة كـ nullable حتى تُمرَّر القيمة المفقودة إلى طبقة الخدمة
    /// وتُرفض عبر <c>ValidationErrorCollector</c> بنفس شكل الخطأ الموحّد.
    /// </summary>
    public IReadOnlyList<ReceiveStockLineRequest>? Lines { get; init; }
}

/// <summary>
/// يمثل سطراً واحداً داخل مستند صرف للمطبخ (<c>POST /api/stock/issue</c>).
/// حماية ضد Over-posting: ممنوع وجود <c>UnitCost</c> هنا لأن الصرف يتم دائماً بمتوسط التكلفة الحالي المحسوب على الخادم فقط.
/// </summary>
public sealed record IssueStockLineRequest
{
    /// <summary>
    /// معرّف المنتج المصروف (القيمة الافتراضية <c>0</c> مرفوضة تلقائياً في التحقق).
    /// </summary>
    public int ProductId { get; init; }

    /// <summary>
    /// الكمية المطلوب صرفها حتى 3 منازل عشرية (يجب أن تكون أكبر من الصفر، لذا يُرفض <c>0m</c> في التحقق).
    /// </summary>
    public decimal Quantity { get; init; }
}

/// <summary>
/// طلب تسجيل مستند صرف مخزون للمطبخ كامل بنمط الكل أو لا شيء (<c>POST /api/stock/issue</c>).
/// </summary>
public sealed record IssueStockRequest
{
    /// <summary>
    /// مرجع إذن الصرف (اختياري).
    /// </summary>
    public string? Reference { get; init; }

    /// <summary>
    /// قائمة سطور الصرف. معرّفة كـ nullable حتى تُمرَّر القيمة المفقودة إلى طبقة الخدمة
    /// وتُرفض عبر <c>ValidationErrorCollector</c> بنفس شكل الخطأ الموحّد.
    /// </summary>
    public IReadOnlyList<IssueStockLineRequest>? Lines { get; init; }
}

/// <summary>
/// طلب تنفيذ تسوية جرد فعلي لمنتج واحد (<c>POST /api/stock/adjust</c>).
/// </summary>
public sealed record AdjustStockRequest
{
    /// <summary>
    /// معرّف المنتج المراد جرده (القيمة الافتراضية <c>0</c> مرفوضة تلقائياً في التحقق).
    /// </summary>
    public int ProductId { get; init; }

    /// <summary>
    /// الكمية المجردة فعلياً حتى 3 منازل عشرية (يجب أن تكون صفراً أو أكبر).
    /// جرى تعريفها كـ <c>decimal?</c> خصيصاً حتى لا يتحول غياب الحقل في JSON بصمت إلى <c>0m</c>
    /// فيُصفّر رصيد المنتج بالخطأ؛ وبذلك تكتشف طبقة الخدمة الغياب وترفضه عبر <c>ValidationErrorCollector</c>.
    /// </summary>
    public decimal? CountedQuantity { get; init; }

    /// <summary>
    /// سبب التسوية المخزنية (إلزامي في طبقة الخدمة عند تنفيذ الجرد).
    /// </summary>
    public string? Reason { get; init; }
}
