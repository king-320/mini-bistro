using MiniStock.Application.DTOs.Stock;

namespace MiniStock.Application.Interfaces;

/// <summary>
/// واجهة خدمة عمليات المخزون (الاستلام، الصرف، وتسوية الجرد) وفق قواعد التكلفة الرسمية.
/// تُنفّذ كل عملية داخل معاملة قاعدة بيانات ذرّية واحدة (الكل أو لا شيء).
/// </summary>
public interface IStockService
{
    /// <summary>
    /// يسجّل مستند استلام مشتريات كامل ويُحدّث متوسط التكلفة المرجّح والأرصدة بالتسلسل داخل معاملة واحدة.
    /// </summary>
    /// <param name="request">بيانات مستند الاستلام وسطوره.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>الحركات المُنشأة والأرصدة النهائية المحدّثة للمنتجات المتأثرة.</returns>
    Task<StockDocumentResultDto> ReceiveAsync(
        ReceiveStockRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// يسجّل مستند صرف للمطبخ بالمتوسط الحالي داخل معاملة واحدة، ويرفض المستند كاملاً عند نقص رصيد أي سطر.
    /// </summary>
    /// <param name="request">بيانات مستند الصرف وسطوره.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>الحركات المُنشأة والأرصدة النهائية المحدّثة للمنتجات المتأثرة.</returns>
    Task<StockDocumentResultDto> IssueAsync(
        IssueStockRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// ينفّذ تسوية جرد فعلي لمنتج واحد ويُسجّل حركة بالفرق دون تغيير متوسط التكلفة الحالي.
    /// </summary>
    /// <param name="request">بيانات الجرد الفعلي وسببه.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>بيانات المنتج بعد التسوية وحركة التسوية المُنشأة.</returns>
    Task<StockAdjustResultDto> AdjustAsync(
        AdjustStockRequest request,
        CancellationToken cancellationToken = default);
}
