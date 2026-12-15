// استيراد مكتبة SQLite لفحص رمز خطأ تعارض المفتاح الخارجي بدقة عند الحذف
using Microsoft.Data.Sqlite;
// استيراد مكتبة EF Core لاستخدام الاستعلامات غير المتزامنة مثل ToListAsync و CountAsync و AnyAsync
using Microsoft.EntityFrameworkCore;
// استيراد استثناء ConflictException لترجمة تعارض الحذف في قاعدة البيانات إلى 409 Conflict
using MiniBistro.Application.Common.Exceptions;
// استيراد واجهة مستودع القائمة لتنفيذ العقد المعتمد في طبقة Application
using MiniBistro.Application.Interfaces.Repositories;
// استيراد كيان MenuItem من طبقة Domain
using MiniBistro.Domain.Entities;
// استيراد تعداد MenuCategory للفلترة حسب التصنيف
using MiniBistro.Domain.Enums;
// استيراد سياق قاعدة البيانات ApplicationDbContext
using MiniBistro.Infrastructure.Persistence;

// تعريف نطاق الأسماء للمستودعات داخل طبقة Infrastructure
namespace MiniBistro.Infrastructure.Repositories;

// تنفيذ مستودع أصناف القائمة باستخدام EF Core و SQLite مع تطبيق قواعد البحث والترقيم وحماية الحذف
public class MenuItemRepository : IMenuItemRepository
{
    // رمز الخطأ الموسع في SQLite الذي يدل تحديداً على انتهاك قيد المفتاح الخارجي (SQLITE_CONSTRAINT_FOREIGNKEY)
    private const int SqliteForeignKeyConstraintErrorCode = 787;

    // مرجع خاص للقراءة فقط لسياق قاعدة البيانات يُحقن عبر Dependency Injection
    private readonly ApplicationDbContext _context;

    // مُنشئ المستودع يستقبل ApplicationDbContext ويحفظه للاستخدام في جميع العمليات
    public MenuItemRepository(ApplicationDbContext context)
    {
        // التحقق من أن السياق المحقون ليس null لحماية المستودع من أخطاء التهيئة
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    // جلب صفحة من الأصناف مع البحث غير الحساس لحالة الأحرف والفلترة بالتصنيف وحساب العدد الكلي قبل الترقيم
    public async Task<(IReadOnlyList<MenuItem> Items, int TotalCount)> GetPagedAsync(
        string? search,
        MenuCategory? category,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        // حماية دفاعية للتأكد من أن رقم الصفحة وحجمها موجبان حتى لو استُدعي المستودع مباشرة خارج MenuService
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        // بدء بناء الاستعلام على جدول MenuItems مع AsNoTracking لأن النتيجة للعرض فقط ولتسريع الأداء
        var query = _context.MenuItems
            .AsNoTracking()
            .AsQueryable();

        // تطبيق فلتر البحث بالاسم إذا أرسل المستخدم نص بحث غير فارغ
        if (!string.IsNullOrWhiteSpace(search))
        {
            // تحويل نص البحث إلى أحرف صغيرة لضمان بحث غير حساس لحالة الأحرف (Case-Insensitive) في SQLite
            var loweredSearch = search.Trim().ToLower();

            // تصفية الأصناف التي يحتوي اسمها على نص البحث الممرر بشكل آمن ضد حقن الاستعلامات
            query = query.Where(m => m.Name.ToLower().Contains(loweredSearch));
        }

        // تطبيق فلتر التصنيف (Food أو Drink) إذا تم تحديده
        if (category.HasValue)
        {
            // حصر النتائج في التصنيف المطلوب فقط
            query = query.Where(m => m.Category == category.Value);
        }

        // حساب العدد الإجمالي الكلي لجميع الأصناف المطابقة قبل تطبيق Skip و Take كما هو مطلوب في PagedResult
        var totalCount = await query.CountAsync(cancellationToken);

        // حساب مقدار الإزاحة باستخدام long لتفادي تجاوز حدود int (Integer Overflow) إذا أُرسل رقم صفحة ضخم
        var skip = ((long)page - 1) * pageSize;

        // إرجاع قائمة فارغة بأمان إذا تجاوزت الإزاحة الحد الأقصى لنوع int الذي تقبله دالة Skip
        if (skip > int.MaxValue)
        {
            // إرجاع مصفوفة فارغة مع الاحتفاظ بالعدد الإجمالي الصحيح
            return (Array.Empty<MenuItem>(), totalCount);
        }

        // ترتيب النتائج بترتيب حتمي ثابت (الاسم ثم المعرّف) ثم اقتطاع الصفحة المطلوبة فقط
        var items = await query
            .OrderBy(m => m.Name)
            .ThenBy(m => m.Id)
            .Skip((int)skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // إرجاع عناصر الصفحة الحالية مع العدد الكلي المطابق
        return (items, totalCount);
    }

    // جلب صنف واحد بواسطة معرّفه بدون AsNoTracking ليظل متتبعاً وقابلاً للتعديل أو الحذف في MenuService
    public async Task<MenuItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        // البحث عن الصنف المطابق للمعرّف وإرجاعه أو إرجاع null إذا لم يوجد
        return await _context.MenuItems
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }

    // جلب مجموعة أصناف دفعة واحدة في استعلام واحد لتجنب مشكلة تعدد الاستعلامات (N+1) عند إنشاء طلب
    public async Task<IReadOnlyDictionary<int, MenuItem>> GetByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken cancellationToken = default)
    {
        // إرجاع قاموس فارغ فوراً دون استعلام قاعدة البيانات إذا كانت المجموعة الممررة null
        if (ids is null)
        {
            // إرجاع قاموس فارغ لتجنب استعلام غير مجدٍ
            return new Dictionary<int, MenuItem>();
        }

        // استخراج المعرّفات الموجبة الفريدة فقط لمنع تكرار المعرّفات في جملة IN داخل SQL
        var distinctIds = ids
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        // إرجاع قاموس فارغ فوراً دون استعلام قاعدة البيانات إذا لم تتبقَّ أي معرّفات صالحة
        if (distinctIds.Count == 0)
        {
            // تجنب إرسال استعلام فارغ إلى SQLite
            return new Dictionary<int, MenuItem>();
        }

        // تنفيذ استعلام واحد لجلب جميع الأصناف المطلوبة بدون تتبع لتسريع القراءة
        var items = await _context.MenuItems
            .AsNoTracking()
            .Where(m => distinctIds.Contains(m.Id))
            .ToListAsync(cancellationToken);

        // تحويل القائمة المسترجعة إلى قاموس مفهرس بمعرّف الصنف لسرعة الوصول O(1) في OrderService
        return items.ToDictionary(m => m.Id);
    }

    // التحقق مما إذا كان الصنف مستخدماً في أي سطر طلب سابق لمنع حذفه
    public async Task<bool> IsUsedInAnyOrderAsync(int menuItemId, CancellationToken cancellationToken = default)
    {
        // فحص وجود أي سطر في جدول OrderItems يشير إلى هذا الصنف بأسرع استعلام ممكن (EXISTS)
        return await _context.OrderItems
            .AsNoTracking()
            .AnyAsync(oi => oi.MenuItemId == menuItemId, cancellationToken);
    }

    // إضافة صنف جديد إلى متتبع التغييرات في EF Core دون تنفيذ حفظ مبكر
    public async Task AddAsync(MenuItem item, CancellationToken cancellationToken = default)
    {
        // التحقق من أن الكيان الممرر ليس null
        ArgumentNullException.ThrowIfNull(item);

        // إضافة الكيان إلى DbSet ليتم حفظه عند استدعاء SaveChangesAsync
        await _context.MenuItems.AddAsync(item, cancellationToken);
    }

    // تعليم الصنف للحذف في متتبع التغييرات تمهيداً لتنفيذ الحذف عند استدعاء SaveChangesAsync
    public void Remove(MenuItem item)
    {
        // التحقق من أن الكيان الممرر ليس null
        ArgumentNullException.ThrowIfNull(item);

        // وضع حالة الكيان كمحذوف (Deleted) في Change Tracker
        _context.MenuItems.Remove(item);
    }

    // حفظ جميع التغييرات المعلقة مع التقاط تعارض المفتاح الخارجي عند حذف صنف مرتبط بطلب وترجمته لـ ConflictException
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // التحقق مسبقاً مما إذا كانت هناك عملية حذف جارية على كيان MenuItem في هذه الجلسة
        var hasPendingMenuItemDeletion = _context.ChangeTracker
            .Entries<MenuItem>()
            .Any(entry => entry.State == EntityState.Deleted);

        try
        {
            // تنفيذ جميع التغييرات المعلقة في قاعدة البيانات داخل معاملة واحدة
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (hasPendingMenuItemDeletion && IsForeignKeyConstraintViolation(ex))
        {
            // ترجمة خطأ قيد المفتاح الخارجي (Restrict) إلى ConflictException ليُرجع API رمز 409 Conflict
            throw new ConflictException("Menu item cannot be deleted because it is referenced by existing orders.");
        }
    }

    // دالة مساعدة خاصة تفحص بدقة ما إذا كان استثناء قاعدة البيانات ناتجاً عن انتهاك قيد المفتاح الخارجي في SQLite
    private static bool IsForeignKeyConstraintViolation(DbUpdateException exception)
    {
        // فحص الاستثناء الداخلي للتأكد أنه SqliteException ويحمل رمز خطأ المفتاح الخارجي (787)
        if (exception.InnerException is SqliteException sqliteException)
        {
            // التحقق من الرمز الموسع 787 أو نص رسالة قيد المفتاح الخارجي في SQLite
            return sqliteException.SqliteExtendedErrorCode == SqliteForeignKeyConstraintErrorCode
                   || sqliteException.Message.Contains("FOREIGN KEY constraint failed", StringComparison.OrdinalIgnoreCase);
        }

        // إرجاع false لأي خطأ قاعدة بيانات آخر حتى لا نخفي الأعطال الحقيقية غير المتعلقة بالحذف
        return false;
    }
}