// استيراد الاستثناءات المخصصة لرمي أخطاء التحقق (400) وعدم الوجود (404) والتعارض (409)
using MiniBistro.Application.Common.Exceptions;
// استيراد نموذج الترقيم العام لإرجاع نتائج قائمة الطعام مقسمة إلى صفحات
using MiniBistro.Application.Common.Models;
// استيراد كائنات نقل بيانات القائمة (Request و Response DTOs)
using MiniBistro.Application.DTOs.Menu;
// استيراد واجهة مستودع القائمة للتعامل مع البيانات دون الاعتماد على EF Core
using MiniBistro.Application.Interfaces.Repositories;
// استيراد واجهة خدمة القائمة لتنفيذ العقد المعتمد
using MiniBistro.Application.Interfaces.Services;
// استيراد كيان MenuItem من طبقة Domain
using MiniBistro.Domain.Entities;
// استيراد تعداد MenuCategory للتمييز بين الطعام والمشروبات
using MiniBistro.Domain.Enums;

// تعريف نطاق الأسماء للخدمات داخل طبقة Application
namespace MiniBistro.Application.Services;

// تنفيذ خدمة إدارة قائمة الطعام المسؤولة عن قواعد البحث والترقيم والتحقق وعمليات الإضافة والتعديل والحذف
public class MenuService : IMenuService
{
    // ثابت يحدد الحد الأقصى المسموح به لحجم الصفحة الواحدة لمنع طلب آلاف السجلات دفعة واحدة
    public const int MaxPageSize = 100;

    // مرجع خاص للقراءة فقط لواجهة مستودع القائمة يتم حقنه عبر Dependency Injection
    private readonly IMenuItemRepository _menuItemRepository;

    // مُنشئ الخدمة يستقبل مستودع القائمة ويحفظه للاستخدام في جميع العمليات
    public MenuService(IMenuItemRepository menuItemRepository)
    {
        // حفظ المرجع المحقون والتأكد من أنه ليس null لحماية الخدمة من أخطاء التهيئة
        _menuItemRepository = menuItemRepository ?? throw new ArgumentNullException(nameof(menuItemRepository));
    }

    // استرجاع قائمة الأصناف مع البحث والفلترة والترقيم بعد التحقق من صحة المعاملات
    public async Task<PagedResult<MenuItemDto>> GetMenuAsync(
        string? search,
        string? category,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        // التحقق من أن رقم الصفحة يبدأ من 1 فأكثر ورفض الأرقام الصفرية أو السالبة برسالة 400 واضحة
        if (page < 1)
        {
            // رمي استثناء تحقق يوضح أن رقم الصفحة يجب أن يكون 1 على الأقل
            throw new AppValidationException("Page number must be at least 1.");
        }

        // التحقق من أن حجم الصفحة يقع ضمن النطاق المسموح به (بين 1 و MaxPageSize)
        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            // رمي استثناء تحقق يوضح الحدود المسموحة لحجم الصفحة
            throw new AppValidationException($"Page size must be between 1 and {MaxPageSize}.");
        }

        // تهيئة متغير التصنيف الاختياري بقيمة null في حال لم يطلب المستخدم فلترة بالتصنيف
        MenuCategory? parsedCategory = null;

        // فحص ما إذا أرسل المستخدم قيمة لفلتر التصنيف لتحويلها والتحقق من صحتها بصرامة
        if (!string.IsNullOrWhiteSpace(category))
        {
            // استدعاء دالة التحليل الصارمة التي تقبل Food أو Drink فقط وترفض النصوص الرقمية أو الخاطئة
            parsedCategory = ParseCategoryStrict(category);
        }

        // تنظيف نص البحث من المسافات الزائدة وتحويله إلى null إذا كان فارغاً لتبسيط استعلام المستودع
        var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();

        // استدعاء المستودع لجلب عناصر الصفحة الحالية والعدد الكلي المطابق قبل الترقيم
        var (items, totalCount) = await _menuItemRepository.GetPagedAsync(
            normalizedSearch,
            parsedCategory,
            page,
            pageSize,
            cancellationToken);

        // تحويل كيانات Domain المسترجعة إلى قائمة MenuItemDto للعرض الآمن في الواجهة الأمامية
        var dtoItems = items.Select(MapToDto).ToList();

        // تغليف العناصر والعدد الكلي ومعلومات الصفحة داخل كائن PagedResult وإرجاعه
        return new PagedResult<MenuItemDto>(dtoItems, totalCount, page, pageSize);
    }

    // استرجاع تفاصيل صنف واحد بواسطة معرّفه أو رمي NotFoundException (404) إذا لم يكن موجوداً
    public async Task<MenuItemDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        // التحقق من أن المعرّف موجب قبل استعلام قاعدة البيانات لتجنب استعلام غير مجدٍ
        if (id <= 0)
        {
            // رمي استثناء عدم الوجود ليُترجم إلى 404 Not Found
            throw new NotFoundException($"Menu item with ID {id} was not found.");
        }

        // البحث عن الصنف في المستودع بواسطة المعرّف
        var item = await _menuItemRepository.GetByIdAsync(id, cancellationToken);

        // التحقق من وجود الصنف في قاعدة البيانات
        if (item is null)
        {
            // رمي استثناء عدم الوجود مع رسالة واضحة تحدد المعرّف المفقود
            throw new NotFoundException($"Menu item with ID {id} was not found.");
        }

        // تحويل الكيان إلى DTO وإرجاعه
        return MapToDto(item);
    }

    // إنشاء صنف جديد في القائمة بعد التحقق الكامل من المدخلات وحفظه في قاعدة البيانات
    public async Task<MenuItemDto> CreateAsync(CreateMenuItemRequest request, CancellationToken cancellationToken = default)
    {
        // التحقق من أن جسم الطلب المرسل ليس فارغاً
        if (request is null)
        {
            // رمي استثناء تحقق (400) عند إرسال جسم طلب فارغ
            throw new AppValidationException("Request body cannot be null.");
        }

        // التحقق من الاسم والسعر والتصنيف والحصول على قيمة MenuCategory المحللة بصرامة
        var parsedCategory = ValidateMenuItemInputs(request.Name, request.Category, request.Price);

        // إنشاء كيان MenuItem جديد مع تطبيق قواعد حماية النطاق داخل مُنشئ الكيان أيضاً
        var menuItem = new MenuItem(request.Name, parsedCategory, request.Price, request.IsAvailable);

        // إضافة الكيان الجديد إلى سياق التخزين في المستودع
        await _menuItemRepository.AddAsync(menuItem, cancellationToken);

        // حفظ التغييرات فعلياً في قاعدة البيانات لتوليد المعرّف (Id)
        await _menuItemRepository.SaveChangesAsync(cancellationToken);

        // إرجاع بيانات الصنف المنشأ بعد تحويله إلى MenuItemDto
        return MapToDto(menuItem);
    }

    // تحديث بيانات صنف موجود في القائمة بعد التحقق من وجوده وصحة البيانات الجديدة
    public async Task<MenuItemDto> UpdateAsync(int id, UpdateMenuItemRequest request, CancellationToken cancellationToken = default)
    {
        // التحقق من أن جسم الطلب المرسل ليس فارغاً
        if (request is null)
        {
            // رمي استثناء تحقق (400) عند إرسال جسم طلب فارغ
            throw new AppValidationException("Request body cannot be null.");
        }

        // التحقق من صحة المدخلات الجديدة أولاً قبل الوصول إلى قاعدة البيانات
        var parsedCategory = ValidateMenuItemInputs(request.Name, request.Category, request.Price);

        // التحقق من أن المعرّف موجب قبل الاستعلام
        if (id <= 0)
        {
            // رمي استثناء عدم الوجود (404) للمعرّفات غير الموجودة
            throw new NotFoundException($"Menu item with ID {id} was not found.");
        }

        // جلب الصنف المطلوب تعديله من المستودع
        var menuItem = await _menuItemRepository.GetByIdAsync(id, cancellationToken);

        // التحقق من وجود الصنف المطلوب تعديله
        if (menuItem is null)
        {
            // رمي استثناء عدم الوجود (404) إذا لم يُعثر على الصنف
            throw new NotFoundException($"Menu item with ID {id} was not found.");
        }

        // تحديث بيانات الكيان عبر دالته الداخلية المحمية
        menuItem.Update(request.Name, parsedCategory, request.Price, request.IsAvailable);

        // حفظ التعديلات في قاعدة البيانات
        await _menuItemRepository.SaveChangesAsync(cancellationToken);

        // إرجاع بيانات الصنف بعد التحديث بصيغة MenuItemDto
        return MapToDto(menuItem);
    }

    // حذف صنف من القائمة مع منع الحذف وإرجاع ConflictException (409) إذا كان مستخدماً في أي طلب سابق
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        // التحقق من أن المعرّف موجب قبل الاستعلام
        if (id <= 0)
        {
            // رمي استثناء عدم الوجود (404)
            throw new NotFoundException($"Menu item with ID {id} was not found.");
        }

        // جلب الصنف من المستودع للتأكد من وجوده قبل محاولة الحذف
        var menuItem = await _menuItemRepository.GetByIdAsync(id, cancellationToken);

        // التحقق من وجود الصنف
        if (menuItem is null)
        {
            // رمي استثناء عدم الوجود (404) إذا لم يوجد الصنف
            throw new NotFoundException($"Menu item with ID {id} was not found.");
        }

        // فحص ما إذا كان الصنف مرتبطاً بأي سطر في أي طلب سابق لحماية الفواتير التاريخية
        var isUsed = await _menuItemRepository.IsUsedInAnyOrderAsync(id, cancellationToken);

        // منع الحذف فوراً ورمي ConflictException (409) إذا كان الصنف مستخدماً في طلب سابق
        if (isUsed)
        {
            // رمي استثناء التعارض برسالة واضحة تترجمها طبقة API إلى 409 Conflict
            throw new ConflictException($"Menu item '{menuItem.Name}' (ID: {id}) cannot be deleted because it is used in existing orders.");
        }

        // تعليم الصنف للحذف في المستودع
        _menuItemRepository.Remove(menuItem);

        // تنفيذ الحذف في قاعدة البيانات (مع وجود قيد Restrict في EF Core كطبقة حماية ثانية ضد التزامن)
        await _menuItemRepository.SaveChangesAsync(cancellationToken);
    }

    // دالة مساعدة خاصة للتحقق الموحد من الاسم والتصنيف والسعر وإرجاع التصنيف كـ Enum صالح
    private static MenuCategory ValidateMenuItemInputs(string? name, string? category, decimal price)
    {
        // التحقق من أن اسم الصنف ليس فارغاً أو مجرد مسافات
        if (string.IsNullOrWhiteSpace(name))
        {
            // رمي استثناء تحقق (400) يوضح أن الاسم مطلوب
            throw new AppValidationException("Menu item name cannot be empty.");
        }

        // التحقق من أن طول الاسم بعد إزالة المسافات الزائدة لا يتجاوز الحد الأقصى المعتمد (100 حرف)
        if (name.Trim().Length > MenuItem.MaxNameLength)
        {
            // رمي استثناء تحقق يوضح الحد الأقصى لطول الاسم
            throw new AppValidationException($"Menu item name cannot exceed {MenuItem.MaxNameLength} characters.");
        }

        // التحقق من أن السعر أكبر من صفر كما تشترط قواعد المهمة
        if (price <= 0)
        {
            // رمي استثناء تحقق يرفض الأسعار الصفرية أو السالبة
            throw new AppValidationException("Menu item price must be greater than zero.");
        }

        // التحقق من عدم تجاوز السعر للحد الأقصى العملي المعتمد
        if (price > MenuItem.MaxPrice)
        {
            // رمي استثناء تحقق يوضح الحد الأقصى للسعر
            throw new AppValidationException($"Menu item price cannot exceed {MenuItem.MaxPrice}.");
        }

        // التحقق من التزام السعر بدقة منزلتين عشريتين فقط وفق السياسة الموحدة للنظام
        if (decimal.Round(price, 2) != price)
        {
            // رمي استثناء تحقق عند وجود أكثر من منزلتين عشريتين في السعر
            throw new AppValidationException("Menu item price cannot have more than 2 decimal places.");
        }

        // تحليل التصنيف بصرامة وإرجاعه (سيُرمى AppValidationException إذا كان فارغاً أو null أو غير صالح)
        return ParseCategoryStrict(category);
    }

    // دالة مساعدة تحلل نص التصنيف بصرامة لتقبل "Food" أو "Drink" فقط وترفض القيم الفارغة أو null أو الرقمية مثل "1" أو "2"
    private static MenuCategory ParseCategoryStrict(string? rawCategory)
    {
        // التحقق من أن القيمة ليست null وليست نصاً فارغاً قبل استدعاء Trim لتفادي NullReferenceException
        if (string.IsNullOrWhiteSpace(rawCategory))
        {
            // رمي استثناء تحقق (400) يوضح القيم المعتمدة للتصنيف
            throw new AppValidationException("Invalid category. Allowed values are 'Food' or 'Drink'.");
        }

        // إزالة المسافات الخارجية من النص المدخل قبل المقارنة
        var trimmed = rawCategory.Trim();

        // مطابقة النص مع Food مع تجاهل حالة الأحرف فقط
        if (string.Equals(trimmed, nameof(MenuCategory.Food), StringComparison.OrdinalIgnoreCase))
        {
            // إرجاع قيمة Food المعتمدة من Enum
            return MenuCategory.Food;
        }

        // مطابقة النص مع Drink مع تجاهل حالة الأحرف فقط
        if (string.Equals(trimmed, nameof(MenuCategory.Drink), StringComparison.OrdinalIgnoreCase))
        {
            // إرجاع قيمة Drink المعتمدة من Enum
            return MenuCategory.Drink;
        }

        // رفض أي قيمة أخرى (بما في ذلك الأرقام مثل "1" أو النصوص المجهولة) برسالة تحقق واضحة
        throw new AppValidationException("Invalid category. Allowed values are 'Food' or 'Drink'.");
    }

    // دالة تحويل خاصة (Mapper) تحول كيان MenuItem إلى سجل MenuItemDto النظيف
    private static MenuItemDto MapToDto(MenuItem item)
    {
        // إنشاء كائن MenuItemDto وتعبئته بخصائص الكيان مع تحويل Enum التصنيف إلى نص
        return new MenuItemDto(
            item.Id,
            item.Name,
            item.Category.ToString(),
            item.Price,
            item.IsAvailable);
    }
}