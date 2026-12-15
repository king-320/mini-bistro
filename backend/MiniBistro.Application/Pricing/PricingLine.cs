// استيراد تعداد التصنيفات من طبقة Domain لتمييز أصناف الطعام عن المشروبات أثناء حساب الخصم
using MiniBistro.Domain.Enums;

// تعريف نطاق الأسماء لمكونات التسعير داخل طبقة Application
namespace MiniBistro.Application.Pricing;

// سجل إدخال بسيط يمثل سطراً واحداً يُمرر لمحرك التسعير ليبقى المحرك مستقلاً تماماً عن قاعدة البيانات وعن DTOs
public record PricingLine(
    // تصنيف الصنف (Food أو Drink) لتحديد ما إذا كان السطر مؤهلاً لخصم الـ 10%
    MenuCategory Category,

    // سعر الوحدة الرسمي المجلوب من قاعدة البيانات (وليس من العميل)
    decimal UnitPrice,

    // الكمية المطلوبة من هذا الصنف
    int Quantity
);