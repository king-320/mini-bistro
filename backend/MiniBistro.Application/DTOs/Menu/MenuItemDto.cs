// تعريف نطاق الأسماء لكائنات نقل بيانات القائمة داخل طبقة Application
namespace MiniBistro.Application.DTOs.Menu;

// سجل استجابة (Response DTO) يعرض بيانات صنف القائمة للواجهة الأمامية بشكل آمن ومفصول عن كيان قاعدة البيانات
public record MenuItemDto(
    // المعرّف الفريد للصنف
    int Id,

    // اسم الصنف كما سيظهر في واجهة المطعم والكاشير
    string Name,

    // تصنيف الصنف كنص واضح ("Food" أو "Drink") لتسهيل قراءته وعرضه مباشرة في تطبيق Angular
    string Category,

    // سعر الصنف بالجنيه المصري
    decimal Price,

    // حالة توفر الصنف للطلب (true متاح، false غير متاح)
    bool IsAvailable
);