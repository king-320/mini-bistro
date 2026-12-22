namespace MiniStock.Application.Common.Models;

/// <summary>
/// يجمع ثوابت الترقيم الافتراضية ودالة تطبيع المدخلات للقوائم المرقّمة (المنتجات وسجل الحركات).
/// يعتمد التطبيع بدلاً من رفض القيم غير الصالحة لحماية الذاكرة وضمان تجربة استخدام متماسكة.
/// </summary>
public static class PaginationDefaults
{
    /// <summary>
    /// رقم الصفحة الافتراضي عند إرسال قيمة أقل من 1.
    /// </summary>
    public const int DefaultPage = 1;

    /// <summary>
    /// حجم الصفحة الافتراضي عند إرسال قيمة أقل من 1.
    /// </summary>
    public const int DefaultPageSize = 10;

    /// <summary>
    /// الحد الأقصى المسموح به لحجم الصفحة لمنع تحميل كميات مفرطة من البيانات في الذاكرة.
    /// </summary>
    public const int MaxPageSize = 100;

    /// <summary>
    /// يطبّع رقم الصفحة وحجمها وفق القواعد المعتمدة:
    /// إذا كان <paramref name="page"/> أقل من 1 يُعاد <see cref="DefaultPage"/>،
    /// وإذا كان <paramref name="pageSize"/> أقل من 1 يُعاد <see cref="DefaultPageSize"/>،
    /// وإذا تجاوز <see cref="MaxPageSize"/> يُقيّد به.
    /// </summary>
    /// <param name="page">رقم الصفحة المُمرّر من العميل.</param>
    /// <param name="pageSize">عدد العناصر المطلوبة في الصفحة.</param>
    /// <returns>زوج القيم المطبّعة (رقم الصفحة، حجم الصفحة).</returns>
    public static (int Page, int PageSize) Normalize(int page, int pageSize)
    {
        var normalizedPage = page < 1 ? DefaultPage : page;
        var normalizedPageSize = pageSize < 1
            ? DefaultPageSize
            : Math.Min(pageSize, MaxPageSize);

        return (normalizedPage, normalizedPageSize);
    }
}
