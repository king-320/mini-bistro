// استيراد مكتبة EF Core لاستخدام Include و ThenInclude والترتيب والاستعلامات غير المتزامنة
using Microsoft.EntityFrameworkCore;
// استيراد واجهة مستودع الطلبات لتنفيذ العقد المعتمد في طبقة Application
using MiniBistro.Application.Interfaces.Repositories;
// استيراد كيان Order من طبقة Domain
using MiniBistro.Domain.Entities;
// استيراد سياق قاعدة البيانات ApplicationDbContext
using MiniBistro.Infrastructure.Persistence;

// تعريف نطاق الأسماء للمستودعات داخل طبقة Infrastructure
namespace MiniBistro.Infrastructure.Repositories;

// تنفيذ مستودع الطلبات باستخدام EF Core و SQLite لحفظ الطلبات وعناصرها واسترجاع السجل التاريخي كاملاً
public class OrderRepository : IOrderRepository
{
    // مرجع خاص للقراءة فقط لسياق قاعدة البيانات يُحقن عبر Dependency Injection
    private readonly ApplicationDbContext _context;

    // مُنشئ المستودع يستقبل ApplicationDbContext ويحفظه للاستخدام في عمليات الطلبات
    public OrderRepository(ApplicationDbContext context)
    {
        // التحقق من أن السياق المحقون ليس null
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    // إضافة طلب جديد مع كافة عناصره إلى سياق EF Core دون تنفيذ حفظ مبكر
    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        // التحقق من أن كيان الطلب الممرر ليس null
        ArgumentNullException.ThrowIfNull(order);

        // إضافة الطلب وعناصره التابعة (_items) إلى متتبع التغييرات ليُحفظوا معاً عند استدعاء SaveChangesAsync
        await _context.Orders.AddAsync(order, cancellationToken);
    }

    // جلب جميع الطلبات السابقة مع تفاصيل أسطرها وبيانات كل صنف مرتبط مرتبة من الأحدث إلى الأقدم
    public async Task<IReadOnlyList<Order>> GetAllWithItemsNewestFirstAsync(CancellationToken cancellationToken = default)
    {
        // تنفيذ استعلام قراءة بدون تتبع مع تحميل العلاقات المتداخلة (Order -> Items -> MenuItem) والترتيب التنازلي
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(oi => oi.MenuItem)
            .OrderByDescending(o => o.CreatedAt)
            .ThenByDescending(o => o.Id)
            .ToListAsync(cancellationToken);
    }

    // حفظ الطلب الجديد وعناصره في قاعدة البيانات كوحدة عمل واحدة متكاملة (Transaction)
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // تنفيذ الحفظ الفعلي في قاعدة بيانات SQLite
        await _context.SaveChangesAsync(cancellationToken);
    }
}