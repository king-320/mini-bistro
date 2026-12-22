namespace MiniStock.Application.DTOs.Products;

/// <summary>
/// طلب إنشاء منتج جديد (<c>POST /api/products</c>).
/// حماية ضد Over-posting: لا يحتوي على <c>QuantityOnHand</c> أو <c>AverageCost</c>
/// لأن أي منتج جديد يبدأ دائماً برصيد <c>0</c> ومتوسط تكلفة <c>0</c> على الخادم فقط.
/// </summary>
public sealed record CreateProductRequest
{
    /// <summary>
    /// كود المنتج الفريد المطلوب. معرّف كـ <c>string?</c> لتصل القيم الناقصة إلى طبقة الخدمة
    /// وتُعالَج عبر <c>ValidationErrorCollector</c> بنفس شكل الخطأ الموحّد.
    /// </summary>
    public string? Code { get; init; }

    /// <summary>
    /// اسم المنتج المطلوب. معرّف كـ <c>string?</c> لتوحيد معالجة التحقق في طبقة الخدمة.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// وحدة القياس المطلوبة (مثل kg أو L أو piece). معرّف كـ <c>string?</c> لتوحيد معالجة التحقق في طبقة الخدمة.
    /// </summary>
    public string? Unit { get; init; }

    /// <summary>
    /// حد إعادة الطلب حتى 3 منازل عشرية. القيمة الافتراضية <c>0m</c> قيمة صالحة رياضياً (يجب ألا يكون سالباً).
    /// </summary>
    public decimal ReorderLevel { get; init; }
}

/// <summary>
/// طلب تعديل بيانات منتج قائم (<c>PUT /api/products/{id}</c>).
/// حماية صارمة ضد Over-posting: يقتصر التعديل على الاسم والوحدة وحد إعادة الطلب فقط؛
/// وممنوع تماماً وجود <c>Code</c> أو <c>QuantityOnHand</c> أو <c>AverageCost</c> في هذا العقد.
/// </summary>
public sealed record UpdateProductRequest
{
    /// <summary>
    /// اسم المنتج الجديد المطلوب. معرّف كـ <c>string?</c> لتوحيد معالجة التحقق في طبقة الخدمة.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    /// وحدة القياس الجديدة المطلوبة. معرّف كـ <c>string?</c> لتوحيد معالجة التحقق في طبقة الخدمة.
    /// </summary>
    public string? Unit { get; init; }

    /// <summary>
    /// حد إعادة الطلب الجديد حتى 3 منازل عشرية (يجب ألا يكون سالباً).
    /// </summary>
    public decimal ReorderLevel { get; init; }
}
