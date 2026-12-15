// تعريف نطاق الأسماء لمكونات التسعير داخل طبقة Application
namespace MiniBistro.Application.Pricing;

// واجهة عقد (Contract) لمحرك التسعير تسمح بحقنها في OrderService واختبارها أو استبدالها مستقبلاً دون تعديل الخدمة
public interface IPricingCalculator
{
    // دالة تستقبل أسطر الطلب وتُرجع نتيجة التسعير الكاملة (Subtotal وDiscount وTotal)
    PricingResult Calculate(IReadOnlyCollection<PricingLine> lines);
}