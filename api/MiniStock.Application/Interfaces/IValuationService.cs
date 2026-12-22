using MiniStock.Application.DTOs.Reports;

namespace MiniStock.Application.Interfaces;

/// <summary>
/// واجهة خدمة تقرير تقييم المخزون المالي وفق متوسط التكلفة المرجّح.
/// </summary>
public interface IValuationService
{
    /// <summary>
    /// يعيد تقرير التقييم الكامل لجميع المنتجات (قيمة كل منتج مقرّبة لمنزلتين عشريتين والإجمالي الكلي كمجموع القيم المقرّبة).
    /// </summary>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>تقرير تقييم المخزون الكامل.</returns>
    Task<ValuationReportDto> GetReportAsync(CancellationToken cancellationToken = default);
}
