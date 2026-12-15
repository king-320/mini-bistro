// تعريف نطاق الأسماء لكائنات نقل بيانات القائمة داخل طبقة Application
namespace MiniBistro.Application.DTOs.Menu;

// كائن طلب (Request DTO) يستقبل البيانات المعدّلة لصنف موجود عبر نقطة النهاية PUT /api/menu/{id}
public class UpdateMenuItemRequest
{
    // الاسم الجديد للصنف؛ يُفصل عن CreateMenuItemRequest لتجنب التداخل إذا اختلفت قواعد الإنشاء عن التعديل مستقبلاً
    public string Name { get; set; } = string.Empty;

    // التصنيف الجديد للصنف ("Food" أو "Drink")
    public string Category { get; set; } = string.Empty;

    // السعر الجديد للصنف (لن يؤثر تغييره على الطلبات التاريخية السابقة بفضل UnitPrice المحفوظ في OrderItem)
    public decimal Price { get; set; }

    // حالة توفر الصنف المحدّثة (تفعيل أو إيقاف الصنف عن الطلبات الجديدة)
    public bool IsAvailable { get; set; }
}
