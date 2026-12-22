namespace MiniStock.Application.Common.Models;

/// <summary>
/// نموذج نتيجة القوائم المرقّمة المطابق حرفياً لعقد واجهة البرمجة:
/// <c>{ items, totalCount, page, pageSize }</c>.
/// لم تُضَف أي خصائص زائدة (مثل TotalPages) حفاظاً على دقة العقد الرسمي.
/// </summary>
/// <typeparam name="T">نوع العنصر داخل الصفحة الحالية.</typeparam>
/// <param name="Items">عناصر الصفحة الحالية فقط.</param>
/// <param name="TotalCount">إجمالي عدد السجلات المطابقة للبحث/الفلتر قبل الترقيم.</param>
/// <param name="Page">رقم الصفحة الحالية (بعد التطبيع).</param>
/// <param name="PageSize">حجم الصفحة الحالي (بعد التطبيع).</param>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);
