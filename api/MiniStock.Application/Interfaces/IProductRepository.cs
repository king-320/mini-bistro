using MiniStock.Application.Common.Models;
using MiniStock.Application.DTOs.Products;
using MiniStock.Domain.Entities;

namespace MiniStock.Application.Interfaces;

/// <summary>
/// واجهة مستودع المنتجات والخامات في طبقة التطبيق.
/// تبقى معزولة تماماً عن EF Core و SQLite؛ ولا تستدعي أي دالة فيها حفظاً مباشراً لأن <see cref="IUnitOfWork"/> وحده يملك الحفظ والمعاملات.
/// </summary>
public interface IProductRepository
{
    /// <summary>
    /// يعيد صفحة مرقّمة من المنتجات (قراءة فقط بدون تتبّع) مع دعم البحث غير الحساس لحالة الأحرف وفلتر المخزون المنخفض.
    /// </summary>
    /// <param name="query">معاملات البحث والفلترة والترقيم.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>نتيجة مرقّمة مطابقة لعقد واجهة البرمجة.</returns>
    Task<PagedResult<Product>> GetPagedAsync(ProductQueryParameters query, CancellationToken cancellationToken = default);

    /// <summary>
    /// يجلب منتجاً واحداً للقراءة فقط (بدون تتبّع) عبر معرّفه.
    /// </summary>
    /// <param name="id">معرّف المنتج المطلوب.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>المنتج إن وُجد، أو <c>null</c> إن لم يوجد.</returns>
    Task<Product?> GetByIdReadOnlyAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// يجلب منتجاً واحداً مع تتبّعه داخل سياق البيانات بغرض التعديل أو الحذف أو تسوية الجرد.
    /// </summary>
    /// <param name="id">معرّف المنتج المطلوب.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>المنتج المتتبَّع إن وُجد، أو <c>null</c> إن لم يوجد.</returns>
    Task<Product?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// يجلب مجموعة منتجات متتبَّعة في استعلام واحد فقط (لتجنب مشكلة N+1) عند تنفيذ مستندات الاستلام والصرف متعددة السطور.
    /// يتعامل بأمان مع المعرّفات المكررة أو القائمة الفارغة.
    /// </summary>
    /// <param name="ids">قائمة معرّفات المنتجات المطلوبة.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>قائمة المنتجات المطابقة المتتبَّعة.</returns>
    Task<IReadOnlyList<Product>> GetByIdsForUpdateAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);

    /// <summary>
    /// يجلب جميع المنتجات للقراءة فقط (بدون تتبّع) مرتبةً ترتيباً ثابتاً حسب الكود لإعداد تقرير تقييم المخزون.
    /// </summary>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>قائمة كل المنتجات مرتبة حسب الكود.</returns>
    Task<IReadOnlyList<Product>> GetAllForValuationAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// يتحقق من وجود منتج بنفس الكود بعد إزالة المسافات الزائدة وبشكل غير حساس لحالة الأحرف.
    /// </summary>
    /// <param name="code">كود المنتج المراد فحصه.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns><c>true</c> إذا كان الكود مستخدماً مسبقاً؛ وإلا <c>false</c>.</returns>
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// يتحقق مما إذا كان للمنتج أي حركة مخزنية مسجّلة، للتحقق من إمكانية الحذف قبل تنفيذه.
    /// </summary>
    /// <param name="productId">معرّف المنتج.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns><c>true</c> إذا وجدت حركة واحدة على الأقل؛ وإلا <c>false</c>.</returns>
    Task<bool> HasMovementsAsync(int productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// يضيف منتجاً جديداً إلى التتبّع في انتظار استدعاء <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="product">المنتج الجديد المراد إضافته.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    Task AddAsync(Product product, CancellationToken cancellationToken = default);

    /// <summary>
    /// يضع علامة حذف على المنتج المتتبَّع في انتظار استدعاء <see cref="IUnitOfWork.SaveChangesAsync"/>.
    /// </summary>
    /// <param name="product">المنتج المراد حذفه.</param>
    void Remove(Product product);
}
