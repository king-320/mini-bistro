using MiniStock.Application.DTOs.Reports;
using MiniStock.Application.Interfaces;
using MiniStock.Domain.Costing;

namespace MiniStock.Application.Services;

/// <summary>
/// خدمة إعداد تقرير تقييم المخزون المالي وفق قاعدة التكلفة رقم 7:
/// قيمة كل منتج مقرّبة إلى منزلتين عشريتين بأسلوب AwayFromZero، والإجمالي الكلي هو مجموع القيم المقرّبة.
/// </summary>
public sealed class ValuationService : IValuationService
{
    private readonly IProductRepository _productRepository;

    /// <summary>
    /// ينشئ الخدمة بحقن مستودع المنتجات للقراءة فقط.
    /// </summary>
    /// <param name="productRepository">مستودع المنتجات.</param>
    public ValuationService(IProductRepository productRepository)
    {
        ArgumentNullException.ThrowIfNull(productRepository);
        _productRepository = productRepository;
    }

    /// <inheritdoc />
    public async Task<ValuationReportDto> GetReportAsync(CancellationToken cancellationToken = default)
    {
        var products = await _productRepository.GetAllForValuationAsync(cancellationToken);

        var items = new List<ValuationItemDto>(products.Count);
        var roundedValues = new List<decimal>(products.Count);

        foreach (var product in products)
        {
            var valuation = StockCostingCalculator.CalculateProductValuation(
                product.QuantityOnHand,
                product.AverageCost);

            items.Add(product.ToValuationItemDto(valuation.Value));
            roundedValues.Add(valuation.Value);
        }

        var grandTotal = StockCostingCalculator.CalculateGrandTotal(roundedValues);

        return new ValuationReportDto(
            Items: items,
            GrandTotal: grandTotal);
    }
}
