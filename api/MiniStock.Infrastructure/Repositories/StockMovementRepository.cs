using Microsoft.EntityFrameworkCore;
using MiniStock.Application.Common.Models;
using MiniStock.Application.Interfaces;
using MiniStock.Domain.Entities;
using MiniStock.Infrastructure.Persistence;

namespace MiniStock.Infrastructure.Repositories;

/// <summary>
/// تنفيذ مستودع حركات المخزون باستخدام Entity Framework Core و SQLite.
/// يستفيد من الفهرس المركّب <c>(ProductId, CreatedAt, Id)</c> ومن <c>AsNoTracking()</c> في الاستعلامات،
/// ولا يستدعي <c>SaveChangesAsync</c> مباشرةً التزاماً بمسؤولية <see cref="IUnitOfWork"/>.
/// </summary>
public sealed class StockMovementRepository : IStockMovementRepository
{
    private readonly AppDbContext _context;

    /// <summary>
    /// ينشئ المستودع بحقن سياق قاعدة البيانات <see cref="AppDbContext"/>.
    /// </summary>
    /// <param name="context">سياق قاعدة البيانات الحالي للنطاق (Scope).</param>
    public StockMovementRepository(AppDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    /// <inheritdoc />
    public async Task<PagedResult<StockMovement>> GetPagedByProductIdAsync(
        int productId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (normalizedPage, normalizedPageSize) = PaginationDefaults.Normalize(page, pageSize);

        // قراءة فقط بدون تتبّع وبدون Include لحساب العدد الكلي دون تنفيذ JOIN غير ضروري في COUNT(*).
        var baseQuery = _context.StockMovements
            .AsNoTracking()
            .Where(m => m.ProductId == productId);

        var totalCount = await baseQuery.CountAsync(cancellationToken);

        // نضيف Include(m => m.Product) في استعلام جلب الصفحة فقط لملء ProductCode و ProductName،
        // مع الترتيب التنازلي (CreatedAt DESC, Id DESC) لمطابقة الفهرس المركّب.
        var items = await baseQuery
            .Include(m => m.Product)
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Skip((normalizedPage - 1) * normalizedPageSize)
            .Take(normalizedPageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<StockMovement>(items, totalCount, normalizedPage, normalizedPageSize);
    }

    /// <inheritdoc />
    public async Task AddAsync(StockMovement movement, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(movement);
        await _context.StockMovements.AddAsync(movement, cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddRangeAsync(
        IEnumerable<StockMovement> movements,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(movements);
        await _context.StockMovements.AddRangeAsync(movements, cancellationToken);
    }
}
