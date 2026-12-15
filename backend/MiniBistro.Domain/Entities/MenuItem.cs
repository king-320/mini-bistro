// استيراد نطاق التعدادات للتمكن من استخدام MenuCategory كنوع لخاصية التصنيف
using MiniBistro.Domain.Enums;

// تعريف نطاق الأسماء لكيانات النطاق داخل طبقة Domain لفصلها تنظيمياً عن بقية الطبقات
namespace MiniBistro.Domain.Entities;

// تعريف كيان الصنف في قائمة المطعم لتمثيل بيانات كل وجبة أو مشروب وقواعد صلاحيتها
public class MenuItem
{
    // ثابت عام يحدد الحد الأقصى المسموح به لطول اسم الصنف (100 حرف) لتوحيد القاعدة بين Domain وEF Core والواجهة
    public const int MaxNameLength = 100;

    // ثابت عام يحدد الحد الأقصى المنطقي لسعر الصنف (100,000 جنيه) للتوافق مع دقة عمود قاعدة البيانات ومنع تجاوز السعة عند الضرب
    public const decimal MaxPrice = 100_000m;

    // المعرّف الفريد للصنف (المفتاح الأساسي)؛ private set تمنع تعديله عشوائياً وتترك تعيينه لقاعدة البيانات
    public int Id { get; private set; }

    // اسم الصنف؛ نُهيّئه بنص فارغ مبدئياً لتفادي تحذيرات القيم الفارغة (Nullable) مع منع تعديله مباشرة من الخارج
    public string Name { get; private set; } = string.Empty;

    // تصنيف الصنف (Food أو Drink) باستخدام Enum بدلاً من نص حر لضمان دقة قاعدة التسعير والفلترة
    public MenuCategory Category { get; private set; }

    // سعر الصنف بالجنيه المصري بنوع decimal لضمان دقة الحسابات المالية بدون أخطاء الفواصل العشرية
    public decimal Price { get; private set; }

    // حالة توفر الصنف للطلب؛ تُستخدم لمنع إضافة الأصناف غير المتوفرة إلى الطلبات الجديدة
    public bool IsAvailable { get; private set; }

    // مُنشئ فارغ خاص (private) يحتاجه EF Core فقط لبناء الكائن عند القراءة من قاعدة البيانات دون السماح للمبرمجين بإنشاء صنف ناقص
    private MenuItem()
    {
    }

    // مُنشئ عام يُجبر أي مطور ينشئ صنفاً جديداً على تمرير جميع البيانات المطلوبة والتحقق من صحتها فوراً
    public MenuItem(string name, MenuCategory category, decimal price, bool isAvailable = true)
    {
        // استدعاء دالة التحديث المركزية لتطبيق قواعد التحقق وتعيين القيم دون تكرار الكود
        Update(name, category, price, isAvailable);
    }

    // دالة عامة لتعديل بيانات الصنف مع ضمان عدم كسر أي قاعدة أعمال أثناء التحديث
    public void Update(string name, MenuCategory category, decimal price, bool isAvailable)
    {
        // التحقق من أن الاسم ليس فارغاً أو مجرد مسافات؛ فائدته حماية الكيان من حفظ أصناف بلا اسم
        if (string.IsNullOrWhiteSpace(name))
        {
            // رمي استثناء واضح يحدد السبب واسم المعامل الخاطئ لالتقاطه وإرجاع 400 لاحقاً
            throw new ArgumentException("Menu item name cannot be empty.", nameof(name));
        }

        // تنظيف الاسم من المسافات الزائدة في البداية والنهاية قبل فحص طوله الفعلي
        var trimmedName = name.Trim();

        // التحقق من عدم تجاوز الاسم للحد الأقصى المعتمد (100 حرف) لمنع إدخال نصوص ضخمة
        if (trimmedName.Length > MaxNameLength)
        {
            // رمي استثناء يوضح الحد الأقصى المسموح به لطول اسم الصنف
            throw new ArgumentException($"Menu item name cannot exceed {MaxNameLength} characters.", nameof(name));
        }

        // التحقق من أن قيمة التصنيف تنتمي فعلياً لقيم Enum المعرّفة (Food أو Drink) ومنع الأرقام العشوائية
        if (!Enum.IsDefined(typeof(MenuCategory), category))
        {
            // رمي استثناء عند تمرير تصنيف غير معرّف لحماية سلامة البيانات
            throw new ArgumentException("Invalid menu item category.", nameof(category));
        }

        // التحقق من أن السعر أكبر من صفر كما تفرض قواعد المهمة لمنع الأسعار الصفرية أو السالبة
        if (price <= 0)
        {
            // رمي استثناء يوضح أن السعر يجب أن يكون موجباً وأكبر من الصفر
            throw new ArgumentException("Menu item price must be greater than zero.", nameof(price));
        }

        // التحقق من عدم تجاوز السعر للحد الأقصى العملي لحماية قاعدة البيانات والحسابات من الأرقام الخيالية
        if (price > MaxPrice)
        {
            // رمي استثناء يوضح الحد الأقصى المسموح به لسعر الصنف
            throw new ArgumentException($"Menu item price cannot exceed {MaxPrice}.", nameof(price));
        }

        // التحقق من عدم احتواء السعر على أكثر من منزلتين عشريتين لرفض الدقة الزائدة بدلاً من تقريبها بصمت
        if (decimal.Round(price, 2) != price)
        {
            // رمي استثناء يفرض الالتزام بدقة منزلتين عشريتين فقط للأسعار بالجنيه المصري
            throw new ArgumentException("Menu item price cannot have more than 2 decimal places.", nameof(price));
        }

        // حفظ الاسم النظيف بعد اجتياز جميع شروط الطول والفراغ
        Name = trimmedName;

        // تعيين التصنيف المعتمد بعد التحقق من صحته
        Category = category;

        // حفظ السعر الدقيق ذي المنزلتين العشريتين
        Price = price;

        // تعيين حالة توفر الصنف (متاح أو غير متاح)
        IsAvailable = isAvailable;
    }
}