// تعريف نطاق الأسماء لكائنات نقل بيانات القائمة داخل طبقة Application
namespace MiniBistro.Application.DTOs.Menu;

// كائن طلب (Request DTO) يستقبل البيانات القادمة من شاشة الإدارة لإنشاء صنف جديد في القائمة
public class CreateMenuItemRequest
{
    // اسم الصنف المراد إضافته؛ مهيأ بنص فارغ لتجنب تحذيرات Null وسيتم التحقق منه داخل MenuService وDomain
    public string Name { get; set; } = string.Empty;

    // تصنيف الصنف كنص ("Food" أو "Drink") حتى نتحقق منه في Application ونرجع رسالة 400 واضحة إذا أخطأ المستخدم
    public string Category { get; set; } = string.Empty;

    // سعر الصنف المطلوب تسجيله بالجنيه المصري
    public decimal Price { get; set; }

    // حالة التوفر الافتراضية للصنف الجديد وتبدأ بـ true ليكون متاحاً للطلب فور إضافته ما لم يحدد المدير خلاف ذلك
    public bool IsAvailable { get; set; } = true;
}