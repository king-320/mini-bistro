namespace MiniStock.Domain.Costing;

/// <summary>
/// نتيجة حساب حركة مخزنية واحدة (استلام، صرف، أو تسوية) متضمّنة الرصيد الجديد ومتوسط التكلفة وقيم الحركة المسجّلة.
/// </summary>
/// <param name="NewQuantityOnHand">الكمية الجديدة المتاحة في المخزن بعد تطبيق الحركة.</param>
/// <param name="NewAverageCost">متوسط التكلفة المرجّح الجديد بعد تطبيق الحركة.</param>
/// <param name="MovementQuantity">الكمية الموقّعة للحركة: موجبة (+) للاستلام، سالبة (-) للصرف، وفرق الجرد للتسوية.</param>
/// <param name="MovementUnitCost">تكلفة الوحدة المسجّلة في سجل الحركة لحظة تنفيذها.</param>
public readonly record struct StockBalanceResult(
    decimal NewQuantityOnHand,
    decimal NewAverageCost,
    decimal MovementQuantity,
    decimal MovementUnitCost);

/// <summary>
/// نتيجة تقييم منتج واحد في المخزن وفق قاعدة التكلفة رقم 7.
/// </summary>
/// <param name="QuantityOnHand">الكمية المتاحة للمنتج.</param>
/// <param name="AverageCost">متوسط التكلفة المرجّح الحالي للمنتج.</param>
/// <param name="Value">قيمة المنتج مقرّبة إلى منزلتين عشريتين بأسلوب AwayFromZero.</param>
public readonly record struct ProductValuationResult(
    decimal QuantityOnHand,
    decimal AverageCost,
    decimal Value);
