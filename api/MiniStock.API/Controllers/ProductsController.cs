using Microsoft.AspNetCore.Mvc;
using MiniStock.Application.Common.Models;
using MiniStock.Application.DTOs.Products;
using MiniStock.Application.DTOs.Stock;
using MiniStock.Application.Interfaces;

namespace MiniStock.API.Controllers;

/// <summary>
/// وحدة تحكم خفيفة (Thin Controller) لإدارة المنتجات واستعراض سجل حركاتها.
/// تُفوّض كل منطق الأعمال والتحقق إلى <see cref="IProductService"/>، وتعتمد على
/// <c>ExceptionHandlingMiddleware</c> لمعالجة جميع الأخطاء وتوحيد استجابة <see cref="ProblemDetails"/>.
/// </summary>
[ApiController]
[Route("api/products")]
public sealed class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    /// <summary>
    /// ينشئ وحدة التحكم بحقن خدمة المنتجات فقط.
    /// </summary>
    /// <param name="productService">خدمة إدارة المنتجات وسجل حركاتها.</param>
    public ProductsController(IProductService productService)
    {
        ArgumentNullException.ThrowIfNull(productService);
        _productService = productService;
    }

    /// <summary>
    /// يعيد قائمة مرقّمة من المنتجات مع دعم البحث بالاسم أو الكود وفلتر المخزون المنخفض.
    /// </summary>
    /// <param name="query">معاملات البحث والفلترة والترقيم.</param>
    /// <param name="cancellationToken">رمز إلغاء الطلب.</param>
    /// <returns>صفحة مرقّمة من المنتجات (<c>200 OK</c>).</returns>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ProductDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductDto>>> GetPaged(
        [FromQuery] ProductQueryParameters query,
        CancellationToken cancellationToken)
    {
        var result = await _productService.GetPagedAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// يعيد بيانات منتج واحد عبر معرّفه.
    /// جرى ترك المسار <c>{id}</c> دون قيد <c>:int</c> حتى تعود القيم غير الرقمية كـ <c>400 ProblemDetails</c> موحّد.
    /// </summary>
    /// <param name="id">معرّف المنتج.</param>
    /// <param name="cancellationToken">رمز إلغاء الطلب.</param>
    /// <returns>بيانات المنتج (<c>200 OK</c>) أو <c>400</c>/<c>404 ProblemDetails</c>.</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var product = await _productService.GetByIdAsync(id, cancellationToken);
        return Ok(product);
    }

    /// <summary>
    /// ينشئ منتجاً جديداً برصيد صفري ومتوسط تكلفة صفري، ويعيد <c>201 Created</c> مع ترويسة <c>Location</c>.
    /// </summary>
    /// <param name="request">بيانات إنشاء المنتج.</param>
    /// <param name="cancellationToken">رمز إلغاء الطلب.</param>
    /// <returns>المنتج المُنشأ (<c>201 Created</c>) أو <c>400</c>/<c>409 ProblemDetails</c>.</returns>
    [HttpPost]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductDto>> Create(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _productService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// يعدّل الاسم والوحدة وحد إعادة الطلب فقط لمنتج قائم.
    /// </summary>
    /// <param name="id">معرّف المنتج المطلوب تعديله.</param>
    /// <param name="request">البيانات المسموح بتعديلها فقط.</param>
    /// <param name="cancellationToken">رمز إلغاء الطلب.</param>
    /// <returns>المنتج بعد التعديل (<c>200 OK</c>) أو <c>400</c>/<c>404</c>/<c>409 ProblemDetails</c>.</returns>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductDto>> Update(
        int id,
        [FromBody] UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _productService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// يحذف منتجاً قائماً إن لم تكن لديه أي حركة مخزنية مسجّلة.
    /// </summary>
    /// <param name="id">معرّف المنتج المطلوب حذفه.</param>
    /// <param name="cancellationToken">رمز إلغاء الطلب.</param>
    /// <returns><c>204 No Content</c> أو <c>400</c>/<c>404</c>/<c>409 ProblemDetails</c>.</returns>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        await _productService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// يعيد سجل حركات منتج محدد مرقّماً ومرتّباً من الأحدث للأقدم.
    /// </summary>
    /// <param name="id">معرّف المنتج.</param>
    /// <param name="page">رقم الصفحة المطلوبة.</param>
    /// <param name="pageSize">عدد العناصر في الصفحة.</param>
    /// <param name="cancellationToken">رمز إلغاء الطلب.</param>
    /// <returns>صفحة مرقّمة بحركات المنتج (<c>200 OK</c>) أو <c>400</c>/<c>404 ProblemDetails</c>.</returns>
    [HttpGet("{id}/movements")]
    [ProducesResponseType(typeof(PagedResult<StockMovementDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<StockMovementDto>>> GetMovements(
        int id,
        [FromQuery] int page = PaginationDefaults.DefaultPage,
        [FromQuery] int pageSize = PaginationDefaults.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var movements = await _productService.GetMovementsAsync(id, page, pageSize, cancellationToken);
        return Ok(movements);
    }
}
