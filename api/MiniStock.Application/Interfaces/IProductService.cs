using MiniStock.Application.Common.Models;
using MiniStock.Application.DTOs.Products;
using MiniStock.Application.DTOs.Stock;

namespace MiniStock.Application.Interfaces;

/// <summary>
/// واجهة خدمة إدارة المنتجات واستعراض سجل حركاتها.
/// تُبقي طبقة العرض خفيفة ومعزولة تماماً عن منطق التحقق وقواعد العمل والمستودعات.
/// </summary>
public interface IProductService
{
    /// <summary>
    /// يعيد صفحة مرقّمة من المنتجات مع دعم البحث غير الحساس لحالة الأحرف وفلتر المخزون المنخفض.
    /// </summary>
    /// <param name="query">معاملات البحث والفلترة والترقيم.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>نتيجة مرقّمة ببيانات المنتجات بصيغة <see cref="ProductDto"/>.</returns>
    Task<PagedResult<ProductDto>> GetPagedAsync(
        ProductQueryParameters query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// يعيد بيانات منتج واحد عبر معرّفه، أو يرمي <c>NotFoundException</c> إن لم يوجد.
    /// </summary>
    /// <param name="id">معرّف المنتج.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>بيانات المنتج المطلوبة.</returns>
    Task<ProductDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// ينشئ منتجاً جديداً برصيد صفري ومتوسط تكلفة صفري بعد التحقق من صحة الحقول وعدم تكرار الكود.
    /// </summary>
    /// <param name="request">بيانات إنشاء المنتج.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>المنتج المُنشأ بعد حفظه.</returns>
    Task<ProductDto> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// يعدّل الاسم والوحدة وحد إعادة الطلب فقط لمنتج قائم مع منع تعديل الكود أو الرصيد أو متوسط التكلفة.
    /// </summary>
    /// <param name="id">معرّف المنتج المطلوب تعديله.</param>
    /// <param name="request">البيانات المسموح بتعديلها فقط.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>بيانات المنتج بعد التعديل.</returns>
    Task<ProductDto> UpdateAsync(
        int id,
        UpdateProductRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// يحذف منتجاً قائماً إن لم تكن لديه أي حركة مخزنية مسجّلة، وإلا يرمي <c>ConflictException</c>.
    /// </summary>
    /// <param name="id">معرّف المنتج المطلوب حذفه.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// يعيد صفحة مرقّمة من سجل حركات منتج محدد مرتّبة من الأحدث للأقدم،
    /// بعد التحقق من وجود المنتج نفسه أولاً.
    /// </summary>
    /// <param name="productId">معرّف المنتج.</param>
    /// <param name="page">رقم الصفحة المطلوبة.</param>
    /// <param name="pageSize">عدد العناصر في الصفحة.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>نتيجة مرقّمة بحركات المنتج.</returns>
    Task<PagedResult<StockMovementDto>> GetMovementsAsync(
        int productId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
