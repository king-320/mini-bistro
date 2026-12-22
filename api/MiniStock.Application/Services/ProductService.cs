using MiniStock.Application.Common.Exceptions;
using MiniStock.Application.Common.Models;
using MiniStock.Application.Common.Validation;
using MiniStock.Application.DTOs.Products;
using MiniStock.Application.DTOs.Stock;
using MiniStock.Application.Interfaces;
using MiniStock.Domain.Entities;

namespace MiniStock.Application.Services;

/// <summary>
/// خدمة إدارة المنتجات والخامات واستعراض سجل حركاتها.
/// تتولى تطبيق جميع قواعد التحقق وتطبيع كود المنتج ومنع الحذف عند وجود حركات سابقة.
/// </summary>
public sealed class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly IStockMovementRepository _movementRepository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>
    /// ينشئ الخدمة بحقن مستودعي المنتجات والحركات ووحدة العمل.
    /// </summary>
    /// <param name="productRepository">مستودع المنتجات.</param>
    /// <param name="movementRepository">مستودع حركات المخزون.</param>
    /// <param name="unitOfWork">وحدة العمل المسؤولة عن الحفظ والمعاملات.</param>
    public ProductService(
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
    public async Task<PagedResult<ProductDto>> GetPagedAsync(
        ProductQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var pagedProducts = await _productRepository.GetPagedAsync(query, cancellationToken);
        var items = pagedProducts.Items.Select(p => p.ToDto()).ToList();

        return new PagedResult<ProductDto>(
            Items: items,
            TotalCount: pagedProducts.TotalCount,
            Page: pagedProducts.Page,
            PageSize: pagedProducts.PageSize);
    }

    /// <inheritdoc />
    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdReadOnlyAsync(id, cancellationToken)
            ?? throw new NotFoundException("Product", id);

        return product.ToDto();
    }

    /// <inheritdoc />
    public async Task<ProductDto> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new ValidationErrorCollector();

        var trimmedCode = request.Code?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(trimmedCode))
        {
            errors.Add("code", "كود المنتج مطلوب ولا يمكن أن يكون فارغاً.");
        }
        else if (!StockValidationRules.HasMaxLength(trimmedCode, StockValidationRules.ProductCodeMaxLength))
        {
            errors.Add("code", $"كود المنتج يجب ألا يتجاوز {StockValidationRules.ProductCodeMaxLength} حرفاً.");
        }

        var trimmedName = ValidateNameAndUnitAndReorderLevel(
            request.Name,
            request.Unit,
            request.ReorderLevel,
            errors);

        errors.ThrowIfAny();

        // القرار المعتمد: تطبيع كود المنتج إلى أحرف كبيرة لضمان تطابق فحص التكرار غير الحساس لحالة الأحرف
        // مع فهرس SQLite الفريد (BINARY) حتى تحت السباق المتزامن، واتساقاً مع البيانات الأولية.
        var normalizedCode = trimmedCode.ToUpperInvariant();

        if (await _productRepository.ExistsByCodeAsync(normalizedCode, cancellationToken))
        {
            throw new ConflictException($"كود المنتج '{normalizedCode}' مستخدم بالفعل؛ يجب أن يكون كود المنتج فريداً.");
        }

        // كل منتج جديد يبدأ دائماً بكمية 0 ومتوسط تكلفة 0 وإصدار تزامن 1 على الخادم فقط.
        var product = new Product
        {
            Code = normalizedCode,
            Name = trimmedName.Name,
            Unit = trimmedName.Unit,
            ReorderLevel = request.ReorderLevel,
            QuantityOnHand = 0m,
            AverageCost = 0m,
            Version = 1
        };

        await _productRepository.AddAsync(product, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return product.ToDto();
    }

    /// <inheritdoc />
    public async Task<ProductDto> UpdateAsync(
        int id,
        UpdateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = new ValidationErrorCollector();
        var normalized = ValidateNameAndUnitAndReorderLevel(
            request.Name,
            request.Unit,
            request.ReorderLevel,
            errors);

        errors.ThrowIfAny();

        var product = await _productRepository.GetByIdForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException("Product", id);

        // يقتصر التعديل على الاسم والوحدة وحد إعادة الطلب فقط؛ يُمنع تغيير Code أو QuantityOnHand أو AverageCost.
        product.Name = normalized.Name;
        product.Unit = normalized.Unit;
        product.ReorderLevel = request.ReorderLevel;

        // القرار المعتمد: زيادة رمز التزامن عند تعديل بيانات المنتج أيضاً لحمايته من التعديل المتزامن (Lost Update).
        product.Version++;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return product.ToDto();
    }

    /// <inheritdoc />
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdForUpdateAsync(id, cancellationToken)
            ?? throw new NotFoundException("Product", id);

        if (await _productRepository.HasMovementsAsync(id, cancellationToken))
        {
            throw new ConflictException(
                $"لا يمكن حذف المنتج '{product.Code}' لأنه يمتلك حركات مخزنية مسجّلة.");
        }

        _productRepository.Remove(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<PagedResult<StockMovementDto>> GetMovementsAsync(
        int productId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // نتحقق من وجود المنتج أولاً حتى لا تُعاد قائمة فارغة لمنتج غير موجود بدلاً من خطأ عدم الوجود.
        var product = await _productRepository.GetByIdReadOnlyAsync(productId, cancellationToken)
            ?? throw new NotFoundException("Product", productId);

        var pagedMovements = await _movementRepository.GetPagedByProductIdAsync(
            productId,
            page,
            pageSize,
            cancellationToken);

        var items = pagedMovements.Items
            .Select(movement => movement.ToDto(product))
            .ToList();

        return new PagedResult<StockMovementDto>(
            Items: items,
            TotalCount: pagedMovements.TotalCount,
            Page: pagedMovements.Page,
            PageSize: pagedMovements.PageSize);
    }

    /// <summary>
    /// يتحقق من الحقول المشتركة بين الإنشاء والتعديل (الاسم والوحدة وحد إعادة الطلب) بعد تطبيق Trim().
    /// </summary>
    private static (string Name, string Unit) ValidateNameAndUnitAndReorderLevel(
        string? name,
        string? unit,
        decimal reorderLevel,
        ValidationErrorCollector errors)
    {
        var trimmedName = name?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(trimmedName))
        {
            errors.Add("name", "اسم المنتج مطلوب ولا يمكن أن يكون فارغاً.");
        }
        else if (!StockValidationRules.HasMaxLength(trimmedName, StockValidationRules.ProductNameMaxLength))
        {
            errors.Add("name", $"اسم المنتج يجب ألا يتجاوز {StockValidationRules.ProductNameMaxLength} حرفاً.");
        }

        var trimmedUnit = unit?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(trimmedUnit))
        {
            errors.Add("unit", "وحدة القياس مطلوبة ولا يمكن أن تكون فارغة.");
        }
        else if (!StockValidationRules.HasMaxLength(trimmedUnit, StockValidationRules.ProductUnitMaxLength))
        {
            errors.Add("unit", $"وحدة القياس يجب ألا تتجاوز {StockValidationRules.ProductUnitMaxLength} حرفاً.");
        }

        if (reorderLevel < 0m)
        {
            errors.Add("reorderLevel", "حد إعادة الطلب يجب أن يكون صفراً أو أكبر.");
        }
        else if (!StockValidationRules.IsValidQuantityPrecision(reorderLevel))
        {
            errors.Add("reorderLevel", "حد إعادة الطلب لا يجب أن يتجاوز 3 منازل عشرية.");
        }

        return (trimmedName, trimmedUnit);
    }
}
