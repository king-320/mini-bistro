// تعريف نطاق الأسماء للنماذج المشتركة داخل طبقة Application
namespace MiniBistro.Application.Common.Models;

// سجل عام (Generic Record) يمثل استجابة مرقّمة تطابق تماماً الشكل المطلوب في المهمة { items, totalCount, page, pageSize }
public record PagedResult<T>(
    // قائمة العناصر الموجودة في الصفحة الحالية للقراءة فقط لمنع تعديلها بعد البناء
    IReadOnlyList<T> Items,

    // العدد الإجمالي الكلي لجميع العناصر المطابقة للبحث والفلترة قبل التقسيم لحساب عدد الصفحات في Angular
    int TotalCount,

    // رقم الصفحة الحالية المطلوبة (تبدأ من 1)
    int Page,

    // عدد العناصر المسموح بعرضها في الصفحة الواحدة
    int PageSize
);