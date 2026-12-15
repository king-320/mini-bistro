// استيراد خصائص وحدات التحكم وطرق HTTP وتوثيق رموز الاستجابة القياسية
using Microsoft.AspNetCore.Mvc;
// استيراد نموذج الترقيم العام PagedResult<T> لنوع استجابة القائمة المرقمة
using MiniBistro.Application.Common.Models;
// استيراد كائنات نقل بيانات القائمة (MenuItemDto, CreateMenuItemRequest, UpdateMenuItemRequest)
using MiniBistro.Application.DTOs.Menu;
// استيراد واجهة خدمة القائمة للربط عبر Dependency Injection دون الاعتماد المباشر على Repository أو DbContext
using MiniBistro.Application.Interfaces.Services;

// تعريف نطاق الأسماء لوحدات التحكم داخل طبقة MiniBistro.API
namespace MiniBistro.API.Controllers;

// تفعيل سلوكيات REST API القياسية وتحديد المسار الأساسي لجميع نقاط نهاية القائمة
[ApiController]
[Route("api/menu")]
public class MenuController : ControllerBase
{
    // مرجع خاص للقراءة فقط لواجهة خدمة القائمة؛ يضمن فصل طبقة API عن منطق الأعمال وقاعدة البيانات
    private readonly IMenuService _menuService;

    // حقن IMenuService عبر Constructor Injection مع الحماية من تمرير قيمة فارغة
    public MenuController(IMenuService menuService)
    {
        // التحقق من توفر الخدمة المحقونة قبل حفظها
        _menuService = menuService
            ?? throw new ArgumentNullException(nameof(menuService));
    }

    // 1. جلب قائمة الأصناف مع البحث بالاسم والتصفية حسب التصنيف والترقيم (200 OK أو 400 Bad Request)
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<MenuItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<MenuItemDto>>> GetMenu(
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        // تفويض التحقق من معاملات الترقيم والتصنيف وجلب البيانات إلى طبقة Application
        var result = await _menuService.GetMenuAsync(
            search,
            category,
            page,
            pageSize,
            cancellationToken);

        // إرجاع النتيجة المرقمة مع رمز الحالة 200 OK
        return Ok(result);
    }

    // 2. جلب بيانات صنف واحد بواسطة معرّفه الرقمي (200 OK حتى لو كان غير متاح، أو 404 Not Found)
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MenuItemDto>> GetById(
        int id,
        CancellationToken cancellationToken = default)
    {
        // استدعاء الخدمة لجلب الصنف؛ وعند عدم وجوده تُرمى NotFoundException ليعالجها Middleware المركزي بـ 404
        var menuItem = await _menuService.GetByIdAsync(
            id,
            cancellationToken);

        // إرجاع بيانات الصنف بصيغة MenuItemDto مع رمز الحالة 200 OK
        return Ok(menuItem);
    }

    // 3. إنشاء صنف جديد وإرجاع 201 Created مع ترويسة Location تشير إلى GET /api/menu/{id} (أو 400 Bad Request)
    [HttpPost]
    [ProducesResponseType(typeof(MenuItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MenuItemDto>> Create(
        [FromBody] CreateMenuItemRequest request,
        CancellationToken cancellationToken = default)
    {
        // تفويض التحقق من الاسم والسعر والتصنيف وإنشاء الصنف وحفظه إلى MenuService
        var createdMenuItem = await _menuService.CreateAsync(
            request,
            cancellationToken);

        // إرجاع 201 Created مع رابط الوصول للمورد الجديد في Location Header وبياناته في جسم الاستجابة
        return CreatedAtAction(
            nameof(GetById),
            new { id = createdMenuItem.Id },
            createdMenuItem);
    }

    // 4. تحديث بيانات صنف موجود وإرجاع بياناته بعد التعديل (200 OK أو 400 Bad Request أو 404 Not Found)
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(MenuItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MenuItemDto>> Update(
        int id,
        [FromBody] UpdateMenuItemRequest request,
        CancellationToken cancellationToken = default)
    {
        // تفويض التحقق من المدخلات وتحديث الصنف وحفظه في قاعدة البيانات إلى MenuService
        var updatedMenuItem = await _menuService.UpdateAsync(
            id,
            request,
            cancellationToken);

        // إرجاع بيانات الصنف المحدّثة مع رمز الحالة 200 OK
        return Ok(updatedMenuItem);
    }

    // 5. حذف صنف من القائمة وإرجاع 204 No Content (أو 404 إذا لم يوجد، أو 409 Conflict إذا كان مستخدماً في طلب سابق)
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken = default)
    {
        // تفويض فحص الارتباط بالطلبات وتنفيذ الحذف إلى MenuService؛ ويحوّل Middleware أي ConflictException إلى 409
        await _menuService.DeleteAsync(id, cancellationToken);

        // إرجاع 204 No Content عند نجاح الحذف دون جسم استجابة
        return NoContent();
    }
}