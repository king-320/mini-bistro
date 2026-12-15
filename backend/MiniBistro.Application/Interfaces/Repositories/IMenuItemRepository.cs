// استيراد كيانات Domain للتعامل مع الكيان الحقيقي MenuItem في عمليات القراءة والحفظ
using MiniBistro.Domain.Entities;
// استيراد تعداد التصنيفات لاستخدامه في فلترة القائمة
using MiniBistro.Domain.Enums;

// تعريف نطاق الأسماء لواجهات المستودعات داخل طبقة Application لفصلها عن تفاصيل EF Core
namespace MiniBistro.Application.Interfaces.Repositories;

// واجهة مستودع أصناف القائمة؛ تحدد العمليات التي تحتاجها Application دون كشف كيفية تخزينها في قاعدة البيانات
public interface IMenuItemRepository
{
    // جلب صفحة من الأصناف مع البحث بالاسم والفلترة بالتصنيف، وإرجاع عناصر الصفحة مع العدد الكلي قبل الترقيم
    Task<(IReadOnlyList<MenuItem> Items, int TotalCount)> GetPagedAsync(
        string? search,
        MenuCategory? category,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    // جلب صنف واحد بواسطة معرّفه للتتبع والتعديل أو الحذف، أو إرجاع null إذا لم يكن موجوداً
    Task<MenuItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // جلب مجموعة أصناف دفعة واحدة في استعلام واحد باستخدام معرّفاتها لتجنب مشكلة تعدد الاستعلامات (N+1) عند إنشاء طلب
    Task<IReadOnlyDictionary<int, MenuItem>> GetByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken cancellationToken = default);

    // التحقق مما إذا كان الصنف مستخدماً في أي سطر طلب سابق لمنع حذفه وإرجاع 409 Conflict
    Task<bool> IsUsedInAnyOrderAsync(int menuItemId, CancellationToken cancellationToken = default);

    // إضافة صنف جديد إلى سياق التخزين تمهيداً لحفظه
    Task AddAsync(MenuItem item, CancellationToken cancellationToken = default);

    // تعليم الصنف للحذف من قاعدة البيانات بعد التأكد من عدم ارتباطه بأي طلب
    void Remove(MenuItem item);

    // حفظ جميع التغييرات المعلقة على أصناف القائمة في قاعدة البيانات فعلياً
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
