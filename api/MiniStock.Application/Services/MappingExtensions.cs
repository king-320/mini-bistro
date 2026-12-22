using MiniStock.Application.DTOs.Products;
using MiniStock.Application.DTOs.Reports;
using MiniStock.Application.DTOs.Stock;
using MiniStock.Domain.Entities;

namespace MiniStock.Application.Services;

/// <summary>
/// دوال التحويل اليدوي الصريح (Manual Mapping) بين كيانات طبقة النطاق وعقود نقل البيانات (DTOs).
/// تغني عن مكتبات التحويل الخارجية وتحافظ على وضوح كل حقل وأمانه وقت الترجمة.
/// </summary>
internal static class MappingExtensions
{
    /// <summary>
    /// يحوّل كيان المنتج إلى <see cref="ProductDto"/> مع حساب مؤشر <c>IsLowStock</c> المشتق
    /// لتوحيد منطق شارة المخزون المنخفض مع فلتر <c>lowStockOnly</c>.
    /// </summary>
    /// <param name="product">كيان المنتج المصدر.</param>
    /// <returns>تمثيل <see cref="ProductDto"/> جاهز للإرجاع للواجهة.</returns>
    public static ProductDto ToDto(this Product product)
    {
        ArgumentNullException.ThrowIfNull(product);

        return new ProductDto(
            Id: product.Id,
            Code: product.Code,
            Name: product.Name,
            Unit: product.Unit,
            ReorderLevel: product.ReorderLevel,
            QuantityOnHand: product.QuantityOnHand,
            AverageCost: product.AverageCost,
            IsLowStock: product.QuantityOnHand <= product.ReorderLevel);
    }

    /// <summary>
    /// يحوّل كيان الحركة المخزنية إلى <see cref="StockMovementDto"/> باستخدام المنتج المُمرَّر أو خاصية التنقل <see cref="StockMovement.Product"/>.
    /// يحوّل نوع الحركة إلى نص مقروء (<c>"Receive"</c> أو <c>"Issue"</c> أو <c>"Adjust"</c>).
    /// </summary>
    /// <param name="movement">كيان الحركة المصدر.</param>
    /// <param name="product">كيان المنتج المرتبط اختيارياً عند توفره مباشرةً في الذاكرة.</param>
    /// <returns>تمثيل <see cref="StockMovementDto"/> جاهز للإرجاع للواجهة.</returns>
    /// <exception cref="InvalidOperationException">تُرمى إذا كان كل من <paramref name="product"/> و <see cref="StockMovement.Product"/> غير متوفر.</exception>
    public static StockMovementDto ToDto(this StockMovement movement, Product? product = null)
    {
        ArgumentNullException.ThrowIfNull(movement);

        var resolvedProduct = product ?? movement.Product
            ?? throw new InvalidOperationException(
                $"تعذّر تحويل الحركة ({movement.Id}) إلى DTO لعدم توفر بيانات المنتج المرتبط (ProductId={movement.ProductId}).");

        return new StockMovementDto(
            Id: movement.Id,
            ProductId: movement.ProductId,
            ProductCode: resolvedProduct.Code,
            ProductName: resolvedProduct.Name,
            Type: movement.Type.ToString(),
            Quantity: movement.Quantity,
            UnitCost: movement.UnitCost,
            Reference: movement.Reference,
            Reason: movement.Reason,
            CreatedAt: movement.CreatedAt);
    }

    /// <summary>
    /// يحوّل كيان المنتج وقيمته المقرّبة إلى سطر واحد داخل تقرير تقييم المخزون.
    /// </summary>
    /// <param name="product">كيان المنتج المصدر.</param>
    /// <param name="roundedValue">قيمة المنتج مقرّبة إلى منزلتين عشريتين بأسلوب AwayFromZero.</param>
    /// <returns>سطر <see cref="ValuationItemDto"/>.</returns>
    public static ValuationItemDto ToValuationItemDto(this Product product, decimal roundedValue)
    {
        ArgumentNullException.ThrowIfNull(product);

        return new ValuationItemDto(
            ProductId: product.Id,
            Code: product.Code,
            Name: product.Name,
            Unit: product.Unit,
            QuantityOnHand: product.QuantityOnHand,
            AverageCost: product.AverageCost,
            Value: roundedValue);
    }
}
