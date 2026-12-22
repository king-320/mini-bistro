using MiniStock.Application.Common.Exceptions;
using MiniStock.Application.Common.Validation;
using MiniStock.Application.DTOs.Products;
using MiniStock.Application.DTOs.Stock;
using MiniStock.Application.Interfaces;
using MiniStock.Domain.Costing;
using MiniStock.Domain.Entities;
using MiniStock.Domain.Enums;

namespace MiniStock.Application.Services;

/// <summary>
/// خدمة تنفيذ عمليات المخزون (الاستلام، الصرف، وتسوية الجرد) وفق قواعد التكلفة الثماني الرسمية.
/// تُنفّذ كل عملية داخل معاملة قاعدة بيانات فورية ذرّية (BEGIN IMMEDIATE — All-or-Nothing) عبر <see cref="IUnitOfWork"/>.
/// </summary>
public sealed class StockService : IStockService
{
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _movementRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// ينشئ الخدمة بحقن مستودعي المنتجات والحركات ووحدة العمل.
    /// </summary>
    /// <param name="productRepository">مستودع المنتجات.</param>
    /// <param name="movementRepository">مستودع حركات المخزون.</param>
    /// <param name="unitOfWork">وحدة العمل المسؤولة عن المعاملات والحفظ.</param>
    public StockService(
        IProductRepository productRepository,
        IStockMovementRepository movementRepository,
        IUnitOfWork unitOfWork)
    {
        ArgumentNullException.ThrowIfNull(productRepository);
        ArgumentNullException.ThrowIfNull(movementRepository);
        ArgumentNullException.ThrowIfNull(unitOfWork);

        _productRepository = productRepository;
        _movementRepository = movementRepository;
        _unitOfWork = unitOfWork;
    }

    /// <inheritdoc />
    public async Task<StockDocumentResultDto> ReceiveAsync(
        ReceiveStockRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new ValidationErrorCollector();
        var normalizedReference = ValidateOptionalReference(request.Reference, errors);

        if (request.Lines is null || request.Lines.Count == 0)
        {
            errors.Add("lines", "يجب إدخال سطر واحد على الأقل في مستند الاستلام.");
        }
        else
        {
            for (var i = 0; i < request.Lines.Count; i++)
            {
                var line = request.Lines[i];
                if (line is null)
                {
                    errors.Add($"lines[{i}]", "بيانات السطر مطلوبة ولا يمكن أن تكون فارغة.");
                    continue;
                }

                if (line.ProductId <= 0)
                {
                    errors.Add($"lines[{i}].productId", "معرّف المنتج يجب أن يكون أكبر من الصفر.");
                }

                ValidatePositiveQuantity(line.Quantity, $"lines[{i}].quantity", errors);

                if (line.UnitCost <= 0m)
                {
                    errors.Add($"lines[{i}].unitCost", "تكلفة الوحدة يجب أن تكون أكبر من الصفر.");
                }
                else if (!StockValidationRules.IsValidUnitCostPrecision(line.UnitCost))
                {
                    errors.Add($"lines[{i}].unitCost", "تكلفة الوحدة لا يجب أن تتجاوز 4 منازل عشرية.");
                }
            }
        }

        errors.ThrowIfAny();

        var lines = request.Lines!;

        return await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var uniqueProductIds = lines.Select(l => l.ProductId).Distinct().ToList();
            var trackedProducts = await _productRepository.GetByIdsForUpdateAsync(uniqueProductIds, ct);
            var productsById = trackedProducts.ToDictionary(p => p.Id);

            // القرار المعتمد: جمع كل السطور التي تشير إلى منتجات غير معروفة ورمي AppValidationException دفعةً واحدة.
            var missingProductErrors = new ValidationErrorCollector();
            for (var i = 0; i < lines.Count; i++)
            {
                var productId = lines[i].ProductId;
                if (!productsById.ContainsKey(productId))
                {
                    missingProductErrors.Add(
                        $"lines[{i}].productId",
                        $"المنتج بالمعرّف ({productId}) غير معروف.");
                }
            }

            missingProductErrors.ThrowIfAny();

            // تسلسل زمني حتمي بزيادة Tick واحد لكل سطر لضمان ترتيب تنازلي مستقر مع الفهرس المركّب.
            var baseTimestamp = DateTime.UtcNow;
            var movementEntries = new List<(StockMovement Movement, Product Product)>(lines.Count);
            var updatedProductOrder = new List<Product>(uniqueProductIds.Count);
            var seenProductIds = new HashSet<int>();

            // معالجة السطور بالترتيب المرسَل لدعم تكرار نفس المنتج داخل مستند الاستلام الواحد.
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var product = productsById[line.ProductId];

                var result = StockCostingCalculator.CalculateReceive(
                    oldQuantity: product.QuantityOnHand,
                    oldAverageCost: product.AverageCost,
                    receivedQuantity: line.Quantity,
                    receivedUnitCost: line.UnitCost);

                product.QuantityOnHand = result.NewQuantityOnHand;
                product.AverageCost = result.NewAverageCost;
                product.Version++;

                var movement = new StockMovement
                {
                    ProductId = product.Id,
                    Type = MovementType.Receive,
                    Quantity = result.MovementQuantity,
                    UnitCost = result.MovementUnitCost,
                    Reference = normalizedReference,
                    Reason = null,
                    CreatedAt = baseTimestamp.AddTicks(i)
                };

                movementEntries.Add((movement, product));

                if (seenProductIds.Add(product.Id))
                {
                    updatedProductOrder.Add(product);
                }
            }

            await _movementRepository.AddRangeAsync(movementEntries.Select(x => x.Movement), ct);
            await _unitOfWork.SaveChangesAsync(ct);

            // نبني الـ DTOs بعد الحفظ حتى تكون قيم movement.Id المولّدة عبر Autoincrement قد امتلأت فعلياً.
            var movementDtos = movementEntries
                .Select(entry => entry.Movement.ToDto(entry.Product))
                .ToList();

            var updatedProductDtos = updatedProductOrder
                .Select(product => product.ToDto())
                .ToList();

            return new StockDocumentResultDto(
                Operation: nameof(MovementType.Receive),
                Reference: normalizedReference,
                Movements: movementDtos,
                UpdatedProducts: updatedProductDtos);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<StockDocumentResultDto> IssueAsync(
        IssueStockRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new ValidationErrorCollector();
        var normalizedReference = ValidateOptionalReference(request.Reference, errors);

        if (request.Lines is null || request.Lines.Count == 0)
        {
            errors.Add("lines", "يجب إدخال سطر واحد على الأقل في مستند الصرف.");
        }
        else
        {
            for (var i = 0; i < request.Lines.Count; i++)
            {
                var line = request.Lines[i];
                if (line is null)
                {
                    errors.Add($"lines[{i}]", "بيانات السطر مطلوبة ولا يمكن أن تكون فارغة.");
                    continue;
                }

                if (line.ProductId <= 0)
                {
                    errors.Add($"lines[{i}].productId", "معرّف المنتج يجب أن يكون أكبر من الصفر.");
                }

                ValidatePositiveQuantity(line.Quantity, $"lines[{i}].quantity", errors);
            }
        }

        errors.ThrowIfAny();

        var lines = request.Lines!;

        return await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var uniqueProductIds = lines.Select(l => l.ProductId).Distinct().ToList();
            var trackedProducts = await _productRepository.GetByIdsForUpdateAsync(uniqueProductIds, ct);
            var productsById = trackedProducts.ToDictionary(p => p.Id);

            // جمع كل السطور التي تشير إلى منتجات غير معروفة ورمي AppValidationException دفعةً واحدة.
            var missingProductErrors = new ValidationErrorCollector();
            for (var i = 0; i < lines.Count; i++)
            {
                var productId = lines[i].ProductId;
                if (!productsById.ContainsKey(productId))
                {
                    missingProductErrors.Add(
                        $"lines[{i}].productId",
                        $"المنتج بالمعرّف ({productId}) غير معروف.");
                }
            }

            missingProductErrors.ThrowIfAny();

            var baseTimestamp = DateTime.UtcNow;
            var movementEntries = new List<(StockMovement Movement, Product Product)>(lines.Count);
            var updatedProductOrder = new List<Product>(uniqueProductIds.Count);
            var seenProductIds = new HashSet<int>();

            // معالجة السطور بالترتيب المرسَل؛ فشل أي سطر بـ InsufficientStockException يلغي المعاملة كاملةً (المثالان 7 و 8).
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var product = productsById[line.ProductId];

                var result = StockCostingCalculator.CalculateIssue(
                    oldQuantity: product.QuantityOnHand,
                    oldAverageCost: product.AverageCost,
                    issuedQuantity: line.Quantity);

                product.QuantityOnHand = result.NewQuantityOnHand;
                product.AverageCost = result.NewAverageCost;
                product.Version++;

                var movement = new StockMovement
                {
                    ProductId = product.Id,
                    Type = MovementType.Issue,
                    Quantity = result.MovementQuantity,
                    UnitCost = result.MovementUnitCost,
                    Reference = normalizedReference,
                    Reason = null,
                    CreatedAt = baseTimestamp.AddTicks(i)
                };

                movementEntries.Add((movement, product));

                if (seenProductIds.Add(product.Id))
                {
                    updatedProductOrder.Add(product);
                }
            }

            await _movementRepository.AddRangeAsync(movementEntries.Select(x => x.Movement), ct);
            await _unitOfWork.SaveChangesAsync(ct);

            var movementDtos = movementEntries
                .Select(entry => entry.Movement.ToDto(entry.Product))
                .ToList();

            var updatedProductDtos = updatedProductOrder
                .Select(product => product.ToDto())
                .ToList();

            return new StockDocumentResultDto(
                Operation: nameof(MovementType.Issue),
                Reference: normalizedReference,
                Movements: movementDtos,
                UpdatedProducts: updatedProductDtos);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<StockAdjustResultDto> AdjustAsync(
        AdjustStockRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new ValidationErrorCollector();

        if (request.ProductId <= 0)
        {
            errors.Add("productId", "معرّف المنتج يجب أن يكون أكبر من الصفر.");
        }

        if (!request.CountedQuantity.HasValue)
        {
            errors.Add("countedQuantity", "الكمية المجردة مطلوبة ولا يمكن تركها فارغة.");
        }
        else if (request.CountedQuantity.Value < 0m)
        {
            errors.Add("countedQuantity", "الكمية المجردة يجب أن تكون صفراً أو أكبر.");
        }
        else if (!StockValidationRules.IsValidQuantityPrecision(request.CountedQuantity.Value))
        {
            errors.Add("countedQuantity", "الكمية المجردة لا يجب أن تتجاوز 3 منازل عشرية.");
        }

        var normalizedReason = StockValidationRules.NormalizeOptionalText(request.Reason);
        if (normalizedReason is null)
        {
            errors.Add("reason", "سبب التسوية مطلوب ولا يمكن أن يكون فارغاً.");
        }
        else if (!StockValidationRules.HasMaxLength(normalizedReason, StockValidationRules.ReasonMaxLength))
        {
            errors.Add("reason", $"سبب التسوية يجب ألا يتجاوز {StockValidationRules.ReasonMaxLength} حرفاً.");
        }

        errors.ThrowIfAny();

        var countedQuantity = request.CountedQuantity!.Value;

        return await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var product = await _productRepository.GetByIdForUpdateAsync(request.ProductId, ct)
                ?? throw new AppValidationException(
                    "productId",
                    $"المنتج بالمعرّف ({request.ProductId}) غير معروف.");

            var result = StockCostingCalculator.CalculateAdjust(
                systemQuantity: product.QuantityOnHand,
                currentAverageCost: product.AverageCost,
                countedQuantity: countedQuantity);

            product.QuantityOnHand = result.NewQuantityOnHand;
            product.AverageCost = result.NewAverageCost;
            product.Version++;

            var movement = new StockMovement
            {
                ProductId = product.Id,
                Type = MovementType.Adjust,
                Quantity = result.MovementQuantity,
                UnitCost = result.MovementUnitCost,
                Reference = null,
                Reason = normalizedReason,
                CreatedAt = DateTime.UtcNow
            };

            await _movementRepository.AddAsync(movement, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            return new StockAdjustResultDto(
                Product: product.ToDto(),
                Movement: movement.ToDto(product));
        }, cancellationToken);
    }

    /// <summary>
    /// يطبّع المرجع الاختياري ويتحقق من عدم تجاوز الحد الأقصى المسموح به لطوله.
    /// </summary>
    private static string? ValidateOptionalReference(string? reference, ValidationErrorCollector errors)
    {
        var normalizedReference = StockValidationRules.NormalizeOptionalText(reference);
        if (normalizedReference is not null &&
            !StockValidationRules.HasMaxLength(normalizedReference, StockValidationRules.ReferenceMaxLength))
        {
            errors.Add("reference", $"مرجع المستند يجب ألا يتجاوز {StockValidationRules.ReferenceMaxLength} حرفاً.");
        }

        return normalizedReference;
    }

    /// <summary>
    /// يتحقق أن الكمية موجبة تماماً ولا تتجاوز 3 منازل عشرية.
    /// </summary>
    private static void ValidatePositiveQuantity(decimal quantity, string fieldName, ValidationErrorCollector errors)
    {
        if (quantity <= 0m)
        {
            errors.Add(fieldName, "الكمية يجب أن تكون أكبر من الصفر.");
        }
        else if (!StockValidationRules.IsValidQuantityPrecision(quantity))
        {
            errors.Add(fieldName, "الكمية لا يجب أن تتجاوز 3 منازل عشرية.");
        }
    }
}
