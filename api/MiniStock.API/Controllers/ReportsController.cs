using Microsoft.AspNetCore.Mvc;
using MiniStock.Application.DTOs.Reports;
using MiniStock.Application.Interfaces;

namespace MiniStock.API.Controllers;

/// <summary>
/// وحدة تحكم خفيفة (Thin Controller) لتقارير المخزون المالية.
/// تُفوّض حسابات التقييم إلى <see cref="IValuationService"/> دون أي منطق حسابي داخل طبقة العرض.
/// </summary>
[ApiController]
[Route("api/reports")]
public sealed class ReportsController : ControllerBase
{
    private readonly IValuationService _valuationService;

    /// <summary>
    /// ينشئ وحدة التحكم بحقن خدمة التقييم فقط.
    /// </summary>
    /// <param name="valuationService">خدمة تقرير تقييم المخزون.</param>
    public ReportsController(IValuationService valuationService)
    {
        ArgumentNullException.ThrowIfNull(valuationService);
        _valuationService = valuationService;
    }

    /// <summary>
    /// يعيد تقرير تقييم المخزون لكل منتج (مقرّباً لمنزلتين عشريتين) بالإضافة إلى الإجمالي الكلي.
    /// </summary>
    /// <param name="cancellationToken">رمز إلغاء الطلب.</param>
    /// <returns>تقرير التقييم الكامل (<c>200 OK</c>).</returns>
    [HttpGet("valuation")]
    [ProducesResponseType(typeof(ValuationReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ValuationReportDto>> GetValuation(
        CancellationToken cancellationToken)
    {
        var report = await _valuationService.GetReportAsync(cancellationToken);
        return Ok(report);
    }
}
