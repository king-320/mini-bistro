// تعريف نطاق الأسماء لكائنات نقل بيانات الطلبات داخل طبقة Application
namespace MiniBistro.Application.DTOs.Orders;

// سجل استجابة (Response DTO) يمثل الفاتورة الكاملة المحسوبة على الخادم لعرضها في صفحة الطلبات وبعد إنشاء الطلب
public record OrderDto(
    // المعرّف الفريد للطلب
    int Id,

    // تاريخ ووقت إنشاء الطلب بتوقيت UTC
    DateTime CreatedAt,

    // المجموع الفرعي للطلب قبل الخصم
    decimal Subtotal,

    // قيمة الخصم المطبقة على أصناف الطعام فقط (بحد أقصى 100 جنيه)
    decimal Discount,

    // الإجمالي النهائي المطلوب دفعه بعد الخصم
    decimal Total,

    // قائمة الأسطر التفصيلية داخل الطلب للقراءة فقط
    IReadOnlyList<OrderItemDto> Items
);

// سجل استجابة يمثل تفاصيل سطر واحد داخل الطلب لعرض اسم الصنف وسعره التاريخي وكميته في شاشة الطلبات
public record OrderItemDto(
    // المعرّف الفريد لسطر الطلب
    int Id,

    // معرّف الصنف المرتبط بالسطر
    int MenuItemId,

    // اسم الصنف لتسهيل عرضه مباشرة في Angular دون الحاجة لاستدعاء API إضافي
    string MenuItemName,

    // تصنيف الصنف ("Food" أو "Drink") لإيضاح سبب شموله أو استثنائه من الخصم
    string Category,

    // الكمية المطلوبة من الصنف
    int Quantity,

    // سعر الوحدة التاريخي المحفوظ وقت إنشاء الطلب
    decimal UnitPrice,

    // إجمالي السطر (UnitPrice × Quantity)
    decimal LineTotal
);