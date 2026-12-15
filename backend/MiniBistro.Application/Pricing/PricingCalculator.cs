// استيراد كيانات Domain للوصول إلى الثوابت المعتمدة (MaxPrice و MaxQuantity) وتوحيد القواعد
using MiniBistro.Domain.Entities;
// استيراد تعداد MenuCategory للتمييز بين الطعام (Food) والمشروبات (Drink)
using MiniBistro.Domain.Enums;

// تعريف نطاق الأسماء لمكونات التسعير داخل طبقة Application
namespace MiniBistro.Application.Pricing;

// فئة عديمة الحالة (Stateless) تنفذ قاعدة التسعير الرسمية لمطعم Mini Bistro بدقة واستقلالية تامة عن قاعدة البيانات
public class PricingCalculator : IPricingCalculator
{
    // الحد الأدنى للمجموع الفرعي الكلي للطلب لتفعيل الخصم (500 جنيه مصري)
    public const decimal DiscountThreshold = 500m;

    // نسبة الخصم المطبقة على أصناف الطعام فقط (10%)
    public const decimal FoodDiscountRate = 0.10m;

    // الحد الأقصى المسموح به لقيمة الخصم في الطلب الواحد (100 جنيه مصري)
    public const decimal MaxDiscountCap = 100m;

    // دالة الحساب الرئيسية التي تطبق خطوات قاعدة التسعير الأربع وتعيد Subtotal وDiscount وTotal
    public PricingResult Calculate(IReadOnlyCollection<PricingLine> lines)
    {
        // التحقق من أن قائمة الأسطر ليست فارغة؛ لا يمكن تسعير طلب بلا عناصر
        if (lines is null || lines.Count == 0)
        {
            // رمي استثناء واضح لمنع حساب تسعير على قائمة فارغة
            throw new ArgumentException("Order must contain at least one line to calculate pricing.", nameof(lines));
        }

        // المرور على كل سطر للتحقق من سلامة مدخلاته قبل تنفيذ أي عملية حسابية
        foreach (var line in lines)
        {
            // التحقق من أن العنصر نفسه داخل المجموعة ليس null لتفادي NullReferenceException وإعطاء رسالة خطأ واضحة
            if (line is null)
            {
                // رمي استثناء يوضح أن أسطر التسعير لا يمكن أن تحتوي على قيمة فارغة
                throw new ArgumentException("Pricing line cannot be null.", nameof(lines));
            }

            // التحقق من أن تصنيف الصنف ينتمي لقيم MenuCategory المعرّفة فقط
            if (!Enum.IsDefined(typeof(MenuCategory), line.Category))
            {
                // رمي استثناء عند وجود تصنيف غير معرّف لحماية دقة تصفية الطعام عن المشروبات
                throw new ArgumentException("Invalid menu category in pricing line.", nameof(lines));
            }

            // التحقق من أن الكمية تقع ضمن النطاق الصالح (بين 1 والحد الأقصى MaxQuantity)
            if (line.Quantity < 1 || line.Quantity > OrderItem.MaxQuantity)
            {
                // رمي استثناء إذا كانت الكمية أقل من 1 أو تجاوزت الحد الأقصى
                throw new ArgumentException($"Quantity must be between 1 and {OrderItem.MaxQuantity}.", nameof(lines));
            }

            // التحقق من أن سعر الوحدة موجب ولا يتجاوز الحد الأقصى المعتمد في MenuItem
            if (line.UnitPrice <= 0 || line.UnitPrice > MenuItem.MaxPrice)
            {
                // رمي استثناء عند وجود سعر وحدة غير منطقي
                throw new ArgumentException($"Unit price must be greater than 0 and not exceed {MenuItem.MaxPrice}.", nameof(lines));
            }

            // التحقق من التزام سعر الوحدة بدقة منزلتين عشريتين فقط وفق السياسة الموحدة للنظام
            if (decimal.Round(line.UnitPrice, 2) != line.UnitPrice)
            {
                // رمي استثناء إذا احتوى السعر على أكثر من منزلتين عشريتين
                throw new ArgumentException("Unit price cannot have more than 2 decimal places.", nameof(lines));
            }
        }

        // الخطوة 1: حساب المجموع الفرعي (Subtotal) لجميع الأسطر (طعام + مشروبات) وتقريبه لمنزلتين عشريتين
        var subtotal = decimal.Round(
            lines.Sum(line => line.UnitPrice * line.Quantity),
            2,
            MidpointRounding.AwayFromZero);

        // تهيئة قيمة الخصم بصفر مبدئياً (في حال لم يبلغ الطلب 500 جنيه أو كان مشروبات فقط)
        decimal discount = 0m;

        // الخطوة 2: التحقق مما إذا بلغ المجموع الفرعي للطلب كله 500 جنيه فأكثر لتفعيل الخصم
        if (subtotal >= DiscountThreshold)
        {
            // حساب مجموع أسطر الطعام (Food) فقط لأن المشروبات (Drink) لا تحصل على أي خصم أبداً
            var foodSubtotal = lines
                .Where(line => line.Category == MenuCategory.Food)
                .Sum(line => line.UnitPrice * line.Quantity);

            // حساب خصم 10% من إجمالي الطعام فقط وتقريبه لمنزلتين عشريتين بدقة مالية متوافقة مع Order.ApplyPricing
            var rawFoodDiscount = decimal.Round(
                foodSubtotal * FoodDiscountRate,
                2,
                MidpointRounding.AwayFromZero);

            // الخطوة 3: تطبيق سقف الخصم (الحد الأقصى 100 جنيه) باختيار القيمة الأصغر بين الخصم المحسوب و100
            discount = Math.Min(rawFoodDiscount, MaxDiscountCap);
        }

        // الخطوة 4: حساب الإجمالي النهائي (Subtotal - Discount) وتقريبه لمنزلتين عشريتين
        var total = decimal.Round(
            subtotal - discount,
            2,
            MidpointRounding.AwayFromZero);

        // إرجاع كائن النتيجة النهائي الذي يحمل القيم الثلاث المعتمدة
        return new PricingResult(subtotal, discount, total);
    }
}