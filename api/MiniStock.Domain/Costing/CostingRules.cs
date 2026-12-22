namespace MiniStock.Domain.Costing;

/// <summary>
/// يجمع ثوابت قواعد الدقة والتقريب الرسمية لحسابات المخزون ومتوسط التكلفة المرجّح في مكان واحد،
/// لمنع تناثر الأرقام السحرية وضمان تطابق الحسابات بين طبقة الخدمة والاختبارات.
/// </summary>
public static class CostingRules
{
    /// <summary>
    /// الحد الأقصى للمنازل العشرية المسموح به للكميات (الرصيد، حد إعادة الطلب، كميات الحركات، والجرد).
    /// </summary>
    public const int QuantityMaxDecimalPlaces = 3;

    /// <summary>
    /// الحد الأقصى للمنازل العشرية المسموح به لتكلفة وحدة الشراء عند الاستلام.
    /// </summary>
    public const int UnitCostMaxDecimalPlaces = 4;

    /// <summary>
    /// عدد المنازل العشرية المعتمد عند تقريب متوسط التكلفة المرجّح (قاعدة التكلفة رقم 1).
    /// </summary>
    public const int AverageCostDecimalPlaces = 4;

    /// <summary>
    /// عدد المنازل العشرية المعتمد عند تقريب قيمة كل منتج في تقرير التقييم (قاعدة التكلفة رقم 7).
    /// </summary>
    public const int ValuationDecimalPlaces = 2;

    /// <summary>
    /// أسلوب التقريب الرسمي المعتمد في النظام (التقريب بعيداً عن الصفر عند منتصف المسافة).
    /// </summary>
    public const MidpointRounding RoundingMode = MidpointRounding.AwayFromZero;

    /// <summary>
    /// يتحقق مما إذا كانت القيمة العشرية لا تتجاوز العدد الأقصى المسموح به من المنازل العشرية.
    /// يعتمد على المقارنة الرياضية بعد التقريب بدلاً من فحص الأصفار اللاحقة في التمثيل الداخلي؛
    /// لأن قيمة مثل <c>2.5000m</c> تحمل أصفاراً غير مؤثرة رياضياً وتُمثّل منزلة عشرية واحدة فعلياً.
    /// </summary>
    /// <param name="value">القيمة المراد التحقق من دقتها العشرية.</param>
    /// <param name="maxDecimalPlaces">الحد الأقصى للمنازل العشرية (يجب أن يكون صفراً أو أكبر).</param>
    /// <returns><c>true</c> إذا كانت القيمة ضمن الحد المسموح؛ و<c>false</c> إذا تجاوزته.</returns>
    public static bool HasValidDecimalPlaces(decimal value, int maxDecimalPlaces)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxDecimalPlaces);
        return decimal.Round(value, maxDecimalPlaces, RoundingMode) == value;
    }

    /// <summary>
    /// يقرّب قيمة متوسط التكلفة أو تكلفة الوحدة إلى 4 منازل عشرية باستخدام <see cref="RoundingMode"/>.
    /// </summary>
    /// <param name="value">القيمة المالية المراد تقريبها.</param>
    /// <returns>القيمة مقرّبة إلى <see cref="AverageCostDecimalPlaces"/> منازل عشرية.</returns>
    public static decimal RoundAverageCost(decimal value) =>
        decimal.Round(value, AverageCostDecimalPlaces, RoundingMode);

    /// <summary>
    /// يقرّب قيمة المخزون المالية إلى منزلتين عشريتين باستخدام <see cref="RoundingMode"/>.
    /// </summary>
    /// <param name="value">القيمة المالية المراد تقريبها.</param>
    /// <returns>القيمة مقرّبة إلى <see cref="ValuationDecimalPlaces"/> منازل عشرية.</returns>
    public static decimal RoundValuation(decimal value) =>
        decimal.Round(value, ValuationDecimalPlaces, RoundingMode);
}
