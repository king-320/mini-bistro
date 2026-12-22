namespace MiniStock.Domain.Entities;

/// <summary>
/// يمثل خامة أو منتجاً مخزّناً في مطبخ المطعم.
/// تُحفظ جميع الكميات والتكاليف بنوع decimal حصراً للحفاظ على الدقة المالية والكمية وتفادي أخطاء الفاصلة العائمة.
/// </summary>
public class Product
{
    /// <summary>
    /// المعرّف الأساسي الفريد للمنتج في قاعدة البيانات.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// كود المنتج الفريد (مثل FLR-001). يُفرض تفرده على مستوى قاعدة البيانات عبر Fluent API، ولا يُسمح بتعديله بعد الإنشاء.
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// الاسم الظاهر للمنتج أو الخامة.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// وحدة قياس المنتج (مثل kg أو L أو piece). لا يجوز تركها فارغة.
    /// </summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>
    /// حد إعادة الطلب حتى 3 منازل عشرية. عند بلوغ الكمية المتاحة لهذا الحد أو أقل يُعد المنتج منخفض المخزون.
    /// </summary>
    public decimal ReorderLevel { get; set; } = 0m;

    /// <summary>
    /// الكمية المتاحة حالياً في المخزن. تبدأ بـ 0 عند إنشاء المنتج، وتقبل حتى 3 منازل عشرية، ولا يجوز أن تصبح سالبة أبداً.
    /// </summary>
    public decimal QuantityOnHand { get; set; } = 0m;

    /// <summary>
    /// متوسط التكلفة المرجّح الحالي للوحدة. يبدأ بـ 0، ويُقرّب حتى 4 منازل عشرية عند الاستلام، ويبقى ثابتاً عند الصرف والتسوية أو بلوغ الكمية صفراً.
    /// </summary>
    public decimal AverageCost { get; set; } = 0m;

    /// <summary>
    /// رمز التزامن المتفائل (Optimistic Concurrency Token) المتوافق مع SQLite.
    /// يُزاد يدوياً مع كل تعديل على رصيد المنتج لمنع تعارض عمليات الصرف المتزامنة بدلاً من byte[] RowVersion الذي لا تحدّثه SQLite تلقائياً.
    /// </summary>
    public int Version { get; set; } = 1;

    /// <summary>
    /// سجل حركات المخزون المرتبطة بهذا المنتج (علاقة واحد إلى متعدد).
    /// يمنع حذف المنتج إذا احتوت هذه المجموعة على أي حركة مسجّلة.
    /// </summary>
    public ICollection<StockMovement> Movements { get; set; } = new List<StockMovement>();
}
