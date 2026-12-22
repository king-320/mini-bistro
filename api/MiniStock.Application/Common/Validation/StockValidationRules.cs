using MiniStock.Domain.Costing;

namespace MiniStock.Application.Common.Validation;

/// <summary>
/// ثوابت الأطوال القصوى ودوال التحقق المشتركة القابلة لإعادة الاستخدام في خدمات المنتجات والمخزون.
/// تعتمد قواعد الدقة العشرية على <see cref="CostingRules"/> كمصدر حقيقة واحد لمنع التكرار.
/// </summary>
public static class StockValidationRules
{
    /// <summary>
    /// الحد الأقصى لطول كود المنتج (مطابق لإعداد Fluent API في جدول Products).
    /// </summary>
    public const int ProductCodeMaxLength = 50;

    /// <summary>
    /// الحد الأقصى لطول اسم المنتج (مطابق لإعداد Fluent API في جدول Products).
    /// </summary>
    public const int ProductNameMaxLength = 150;

    /// <summary>
    /// الحد الأقصى لطول وحدة القياس (مطابق لإعداد Fluent API في جدول Products).
    /// </summary>
    public const int ProductUnitMaxLength = 30;

    /// <summary>
    /// الحد الأقصى لطول مرجع حركة المخزون (مطابق لإعداد Fluent API في جدول StockMovements).
    /// </summary>
    public const int ReferenceMaxLength = 100;

    /// <summary>
    /// الحد الأقصى لطول سبب التسوية (مطابق لإعداد Fluent API في جدول StockMovements).
    /// </summary>
    public const int ReasonMaxLength = 250;

    /// <summary>
    /// يطبّع النصوص الاختيارية بإزالة المسافات الزائدة من الطرفين وتحويل النص الفارغ أو المكون من مسافات إلى <c>null</c>.
    /// </summary>
    /// <param name="value">النص الاختياري المراد تطبيعه.</param>
    /// <returns>النص بعد <c>Trim()</c> أو <c>null</c> إن كان فارغاً.</returns>
    public static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// يتحقق أن طول النص لا يتجاوز الحد الأقصى المسموح به.
    /// بالنسبة للنصوص الإلزامية في طبقة الخدمات، يجب تمرير النص بعد استدعاء <c>Trim()</c> أولاً
    /// حتى لا تُحتسب المسافات الزائدة في الطرفين ضمن الطول الفعلي المخزّن.
    /// </summary>
    /// <param name="value">النص المراد فحص طوله (بعد <c>Trim()</c> للنصوص الإلزامية).</param>
    /// <param name="maxLength">الحد الأقصى المسموح به لعدد الأحرف (يجب أن يكون صفراً أو أكبر).</param>
    /// <returns><c>true</c> إذا كان الطول ضمن الحد المسموح؛ و<c>false</c> إذا تجاوزه.</returns>
    public static bool HasMaxLength(string value, int maxLength)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentOutOfRangeException.ThrowIfNegative(maxLength);

        return value.Length <= maxLength;
    }

    /// <summary>
    /// يتحقق أن الكمية لا تتجاوز الحد الأقصى للمنازل العشرية (3 منازل) بالاعتماد على <see cref="CostingRules"/>.
    /// </summary>
    /// <param name="value">قيمة الكمية المراد فحصها.</param>
    /// <returns><c>true</c> إذا كانت ضمن الدقة المسموحة؛ و<c>false</c> إذا تجاوزتها.</returns>
    public static bool IsValidQuantityPrecision(decimal value) =>
        CostingRules.HasValidDecimalPlaces(value, CostingRules.QuantityMaxDecimalPlaces);

    /// <summary>
    /// يتحقق أن تكلفة الوحدة لا تتجاوز الحد الأقصى للمنازل العشرية (4 منازل) بالاعتماد على <see cref="CostingRules"/>.
    /// </summary>
    /// <param name="value">قيمة تكلفة الوحدة المراد فحصها.</param>
    /// <returns><c>true</c> إذا كانت ضمن الدقة المسموحة؛ و<c>false</c> إذا تجاوزتها.</returns>
    public static bool IsValidUnitCostPrecision(decimal value) =>
        CostingRules.HasValidDecimalPlaces(value, CostingRules.UnitCostMaxDecimalPlaces);
}
