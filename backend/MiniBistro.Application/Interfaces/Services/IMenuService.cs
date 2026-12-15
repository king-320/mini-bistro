// استيراد نموذج الترقيم العام لإرجاع نتائج قائمة الطعام مقسمة إلى صفحات
using MiniBistro.Application.Common.Models;
// استيراد كائنات نقل بيانات القائمة (Request و Response DTOs)
using MiniBistro.Application.DTOs.Menu;

// تعريف نطاق الأسماء لواجهات الخدمات داخل طبقة Application
namespace MiniBistro.Application.Interfaces.Services;

// واجهة خدمة إدارة قائمة الطعام؛ تمثل العقد الذي يستدعيه MenuController دون معرفة تفاصيل التنفيذ الداخلي
public interface IMenuService
{
    // استرجاع قائمة الأصناف مع البحث والفلترة والترقيم وإرجاع النتيجة بصيغة PagedResult<MenuItemDto>
    Task<PagedResult<MenuItemDto>> GetMenuAsync(
        string? search,
        string? category,
        int page = 1,
        int pageSize = 10,
        CancellationToken cancellationToken = default);

    // استرجاع تفاصيل صنف واحد بواسطة معرّفه أو رمي NotFoundException إذا لم يوجد
    Task<MenuItemDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    // التحقق من بيانات الصنف الجديد وإنشاؤه وحفظه ثم إرجاع بياناته بصيغة MenuItemDto
    Task<MenuItemDto> CreateAsync(CreateMenuItemRequest request, CancellationToken cancellationToken = default);

    // التحقق من بيانات التعديل وتحديث الصنف الموجود أو رمي NotFoundException إذا لم يوجد
    Task<MenuItemDto> UpdateAsync(int id, UpdateMenuItemRequest request, CancellationToken cancellationToken = default);

    // حذف صنف من القائمة أو رمي NotFoundException إذا لم يوجد أو ConflictException إذا كان مستخدماً في طلب سابق
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
