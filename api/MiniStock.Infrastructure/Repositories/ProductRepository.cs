using Microsoft.EntityFrameworkCore;
using MiniStock.Application.Common.Models;
using MiniStock.Application.Common.Validation;
using MiniStock.Application.DTOs.Products;
using MiniStock.Application.Interfaces;
using MiniStock.Domain.Entities;
using MiniStock.Infrastructure.Persistence;

namespace MiniStock.Infrastructure.Repositories;

/// <summary>
/// تنفيذ مستودع المنتجات باستخدام Entity Framework Core و SQLite.
/// يستخدم <c>AsNoTracking()</c> في جميع استعلامات القراءة لتقليل استهلاك الذاكرة وتحسين الأداء،
/// ولا يستدعي <c>SaveChangesAsync</c> مباشرةً التزاماً بمسؤولية <see cref="IUnitOfWork"/>.
/// </summary>
public sealed class ProductRepository : IProductRepository
{
    private const string LikeEscapeCharacter = @"\";
    private readonly AppDbContext _context;

    /// <summary>
    /// ينشئ المستودع بحقن سياق قاعدة البيانات <see cref="AppDbContext"/>.
    /// </summary>
    /// <param name="context">سياق قاعدة البيانات الحالي للنطاق (Scope).</param>
    public ProductRepository(AppDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    /// <inheritdoc />
    public async Task<PagedResult<Product>> GetPagedAsync(
        ProductQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var (page, pageSize) = PaginationDefaults.Normalize(query.Page, query.PageSize);

        // قراءة فقط بدون تتبّع لتجنب تحميل كائنات التغيير في الذاكرة بقوائم العرض.
        var baseQuery = _context.Products.AsNoTracking();

        var normalizedSearch = StockValidationRules.NormalizeOptionalText(query.Search);
        if (normalizedSearch is not null)
        {
            // نهرّب "\" أولاً ثم "%" ثم "_" لمنع تفسير رموز البدل كاستعلام عشوائي وللحماية من أي مطابقة غير مقصودة.
            var escapedSearch = EscapeLikePattern(normalizedSearch.ToUpperInvariant());
            var pattern = $"%{escapedSearch}%";

            baseQuery = baseQuery.Where(p =>
                EF.Functions.Like(p.Name.ToUpper(), pattern, LikeEscapeCharacter) ||
                EF.Functions.Like(p.Code.ToUpper(), pattern, LikeEscapeCharacter));
        }

        if (query.LowStockOnly)
        {
            // يترجم EF Core 11 SQLite هذه المقارنة تلقائياً عبر الدالة المدمجة ef_compare لمقارنة decimal بدقة كاملة
            // بدلاً من المقارنة النصية الخاطئة، مع بقاء الفلترة والعد والترقيم على خادم قاعدة البيانات بالكامل.
            baseQuery = baseQuery.Where(p => p.QuantityOnHand <= p.ReorderLevel);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);

        // ترتيب ثابت حسب الكود ثم المعرّف لضمان عدم تكرار أو اختفاء صفوف بين الصفحات.
        var items = await baseQuery
            .OrderBy(p => p.Code)
            .ThenBy(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Product>(items, totalCount, page, pageSize);
    }

    /// <inheritdoc />
    public Task<Product?> GetByIdReadOnlyAsync(int id, CancellationToken cancellationToken = default) =>
        _context.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Product?> GetByIdForUpdateAsync(int id, CancellationToken cancellationToken = default) =>
        _context.Products
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Product>> GetByIdsForUpdateAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ids);

        if (ids.Count == 0)
        {
            return Array.Empty<Product>();
        }

        // إزالة المعرّفات المكررة وجلب جميع المنتجات المطلوبة في استعلام SQL واحد فقط لتفادي N+1.
        var uniqueIds = ids.Distinct().ToList();

        return await _context.Products
            .Where(p => uniqueIds.Contains(p.Id))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Product>> GetAllForValuationAsync(CancellationToken cancellationToken = default) =>
        await _context.Products
            .AsNoTracking()
            .OrderBy(p => p.Code)
            .ThenBy(p => p.Id)
            .ToListAsync(cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        // الفحص غير حساس لحالة الأحرف لأن فهرس SQLite الافتراضي (BINARY) حساس لحالة الأحرف،
        // بينما يظل الفهرس الفريد خط دفاع ثانياً على مستوى قاعدة البيانات ضد السباق المتزامن.
        var normalizedCode = code.Trim().ToUpperInvariant();
        return _context.Products
            .AsNoTracking()
            .AnyAsync(p => p.Code.ToUpper() == normalizedCode, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> HasMovementsAsync(int productId, CancellationToken cancellationToken = default) =>
        _context.StockMovements
            .AsNoTracking()
            .AnyAsync(m => m.ProductId == productId, cancellationToken);

    /// <inheritdoc />
    public async Task AddAsync(Product product, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(product);
        await _context.Products.AddAsync(product, cancellationToken);
    }

    /// <inheritdoc />
    public void Remove(Product product)
    {
        ArgumentNullException.ThrowIfNull(product);
        _context.Products.Remove(product);
    }

    /// <summary>
    /// يهرّب أحرف البدل الخاصة بعبارة SQL LIKE بترتيب آمن: "\" أولاً ثم "%" ثم "_".
    /// </summary>
    private static string EscapeLikePattern(string value) =>
        value
            .Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal);
}
