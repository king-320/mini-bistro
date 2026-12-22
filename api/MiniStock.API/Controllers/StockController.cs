using Microsoft.AspNetCore.Mvc;
using MiniStock.Application.DTOs.Stock;
using MiniStock.Application.Interfaces;

namespace MiniStock.API.Controllers;

/// <summary>
/// وحدة تحكم خفيفة (Thin Controller) لتنفيذ عمليات المخزون: الاستلام، الصرف، وتسوية الجرد.
/// تُفوّض كامل منطق التكلفة والتحقق والمعاملات الذرّية إلى <see cref="IStockService"/>.
/// </summary>
[ApiController]
[Route("api/stock")]
public sealed class StockController : ControllerBase
{
    private readonly IStockService _stockService;

    /// <summary>
    /// ينشئ وحدة التحكم بحقن خدمة عمليات المخزون فقط.
    /// </summary>
    /// <param name="stockService">خدمة تنفيذ عمليات المخزون.</param>
    public StockController(IStockService stockService)
    {
        ArgumentNullException.ThrowIfNull(stockService);
        _stockService = stockService;
    }

    /// <summary>
    /// يسجّل مستند استلام مشتريات كامل ويُحدّث متوسط التكلفة المرجّح والأرصدة داخل معاملة واحدة.
    /// </summary>
    /// <param name="request">بيانات مستند الاستلام وسطوره.</param>
    /// <param name="cancellationToken">رمز إلغاء الطلب.</param>
    /// <returns>نتيجة المستند (<c>200 OK</c>) أو <c>400</c>/<c>409 ProblemDetails</c>.</returns>
    [HttpPost("receive")]
    [ProducesResponseType(typeof(StockDocumentResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockDocumentResultDto>> Receive(
        [FromBody] ReceiveStockRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _stockService.ReceiveAsync(request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// يسجّل مستند صرف مخزون للمطبخ بالمتوسط الحالي داخل معاملة واحدة (All-or-Nothing).
    /// </summary>
    /// <param name="request">بيانات مستند الصرف وسطوره.</param>
    /// <param name="cancellationToken">رمز إلغاء الطلب.</param>
    /// <returns>نتيجة المستند (<c>200 OK</c>) أو <c>400</c>/<c>409 ProblemDetails</c>.</returns>
    [HttpPost("issue")]
    [ProducesResponseType(typeof(StockDocumentResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockDocumentResultDto>> Issue(
        [FromBody] IssueStockRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _stockService.IssueAsync(request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// ينفّذ تسوية جرد فعلي لمنتج واحد ويُسجّل حركة الفرق دون تغيير متوسط التكلفة.
    /// </summary>
    /// <param name="request">بيانات الجرد الفعلي وسببه.</param>
    /// <param name="cancellationToken">رمز إلغاء الطلب.</param>
    /// <returns>نتيجة التسوية (<c>200 OK</c>) أو <c>400</c>/<c>409 ProblemDetails</c>.</returns>
    [HttpPost("adjust")]
    [ProducesResponseType(typeof(StockAdjustResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockAdjustResultDto>> Adjust(
        [FromBody] AdjustStockRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _stockService.AdjustAsync(request, cancellationToken);
        return Ok(result);
    }
}
