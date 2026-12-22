namespace MiniStock.Application.DTOs.Reports;

/// <summary>
/// يمثل سطر منتج واحد داخل تقرير تقييم المخزون (<c>GET /api/reports/valuation</c>).
/// </summary>
/// <param name="ProductId">معرّف المنتج.</param>
/// <param name="Code">الكود الفريد للمنتج.</param>
/// <param name="Name">اسم المنتج أو الخامة.</param>
/// <param name="Unit">وحدة قياس المنتج.</param>
/// <param name="QuantityOnHand">الكمية المتاحة حالياً حتى 3 منازل عشرية.</param>
/// <param name="AverageCost">متوسط التكلفة المرجّح الحالي حتى 4 منازل عشرية.</param>
/// <param name="Value">قيمة مخزون المنتج مقرّبة إلى منزلتين عشريتين بأسلوب AwayFromZero (القاعدة 7).</param>
public sealed record ValuationItemDto(
    int ProductId,
    string Code,
    string Name,
    string Unit,
    decimal QuantityOnHand,
    decimal AverageCost,
    decimal Value);

/// <summary>
/// نموذج استجابة تقرير تقييم المخزون الكامل (<c>GET /api/reports/valuation</c>).
/// </summary>
/// <param name="Items">تفاصيل تقييم كل منتج.</param>
/// <param name="GrandTotal">الإجمالي الكلي المحسوب كمجموع القيم المقرّبة للمنتجات (القاعدة 7).</param>
public sealed record ValuationReportDto(
    IReadOnlyList<ValuationItemDto> Items,
    decimal GrandTotal);
