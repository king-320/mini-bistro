using MiniStock.Application.Common.Models;
using MiniStock.Domain.Entities;

namespace MiniStock.Application.Interfaces;

/// <summary>
/// واجهة مستودع حركات المخزون في طبقة التطبيق.
/// لا تستدعي الحفظ مباشرةً؛ لأن <see cref="IUnitOfWork"/> وحده يتولى الحفظ وإدارة المعاملات.
/// </summary>
public interface IStockMovementRepository
{
    /// <summary>
    /// يعيد صفحة مرقّمة من سجل حركات منتج محدد (قراءة فقط بدون تتبّع) مرتّبة من الأحدث للأقدم.
    /// يطبّع قيم الصفحة وحجمها عبر <see cref="PaginationDefaults.Normalize"/> ويجلب بيانات المنتج المرتبطة لملء الكود والاسم.
    /// </summary>
    /// <param name="productId">معرّف المنتج المطلوب استعراض حركاته.</param>
    /// <param name="page">رقم الصفحة المطلوبة.</param>
    /// <param name="pageSize">عدد العناصر في الصفحة.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>نتيجة مرقّمة بالحركات مرتبة تنازلياً.</returns>
    Task<PagedResult<StockMovement>> GetPagedByProductIdAsync(
        int productId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// يضيف حركة مخزنية واحدة إلى التتبّع في انتظار استدعاء <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="movement">الحركة الجديدة.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    Task AddAsync(StockMovement movement, CancellationToken cancellationToken = default);

    /// <summary>
    /// يضيف مجموعة حركات مخزنية دفعةً واحدة إلى التتبّع في انتظار استدعاء <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="movements">قائمة الحركات المراد إضافتها.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    Task AddRangeAsync(IEnumerable<StockMovement> movements, CancellationToken cancellationToken = default);
}
