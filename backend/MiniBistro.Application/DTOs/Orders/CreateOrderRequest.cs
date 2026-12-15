// تعريف نطاق الأسماء لكائنات نقل بيانات الطلبات داخل طبقة Application
namespace MiniBistro.Application.DTOs.Orders;

// كائن طلب (Request DTO) يمثل جسم الطلب المرسل إلى POST /api/orders ويقبل قائمة الأصناف والكميات فقط دون أي أسعار
public class CreateOrderRequest
{
    // قائمة الأسطر المطلوبة في الفاتورة؛ نُهيّئها بقائمة فارغة لمنع خطأ NullReferenceException عند الفحص
    public List<CreateOrderItemRequest> Items { get; set; } = new();
}

// كائن يمثل سطراً واحداً داخل طلب الإنشاء ويقتصر عمداً على المعرّف والكمية لمنع تلاعب العميل بالأسعار
public class CreateOrderItemRequest
{
    // معرّف الصنف المطلوب كما هو محفوظ في قاعدة البيانات
    public int MenuItemId { get; set; }

    // الكمية المطلوبة من هذا الصنف (يجب أن تكون 1 فأكثر)
    public int Quantity { get; set; }
}