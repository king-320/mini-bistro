// استيراد كيان Order من طبقة Domain للتعامل معه في عمليات إنشاء واسترجاع الطلبات
using MiniBistro.Domain.Entities;

// تعريف نطاق الأسماء لواجهات المستودعات داخل طبقة Application
namespace MiniBistro.Application.Interfaces.Repositories;

// واجهة مستودع الطلبات؛ تفصل منطق إنشاء واستعراض الطلبات عن آلية الحفظ في EF Core و SQLite
public interface IOrderRepository
{
    // إضافة طلب جديد مع كافة عناصره التابعة إلى سياق التخزين لحفظها كوحدة واحدة متكاملة
    Task AddAsync(Order order, CancellationToken cancellationToken = default);

    // جلب جميع الطلبات السابقة شاملة عناصرها وأسماء الأصناف المرتبطة مرتبة من الأحدث إلى الأقدم
    Task<IReadOnlyList<Order>> GetAllWithItemsNewestFirstAsync(CancellationToken cancellationToken = default);

    // حفظ الطلب الجديد وعناصره في قاعدة البيانات ضمن عملية حفظ موحدة (Transaction)
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
