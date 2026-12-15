// تعريف نطاق الأسماء لكيانات طبقة Domain (لا نحتاج using System.Linq لتفعيل Implicit Usings في المشروع)
namespace MiniBistro.Domain.Entities;

// تعريف كيان الطلب (Aggregate Root) الذي يدير عناصر الفاتورة ويحمي اتساق إجمالياتها ودورة حياتها
public class Order
{
    // قائمة داخلية خاصة (Backing Field) لتخزين عناصر الطلب وحمايتها من الإضافة أو الحذف العشوائي من خارج الكيان
    private readonly List<OrderItem> _items = new();

    // المعرّف الفريد للطلب (المفتاح الأساسي) وتولّده قاعدة البيانات تلقائياً
    public int Id { get; private set; }

    // تاريخ ووقت إنشاء الطلب بالتوقيت العالمي الموحد (UTC) لترتيب الطلبات بدقة دون التأثر بالمنطقة الزمنية
    public DateTime CreatedAt { get; private set; }

    // المجموع الفرعي للطلب قبل الخصم؛ يحسبه كيان Order داخلياً من مجموع عناصره فقط لضمان مصدر حقيقة وحيد
    public decimal Subtotal { get; private set; }

    // قيمة الخصم المحسوبة على أصناف الطعام فقط وفق قاعدة التسعير في طبقة Application
    public decimal Discount { get; private set; }

    // الإجمالي النهائي المطلوب دفعه (Subtotal - Discount) ويحسبه كيان Order داخلياً لضمان الاتساق الرياضي
    public decimal Total { get; private set; }

    // خاصية حالة قابلة للحفظ والاسترجاع في قاعدة البيانات عبر EF Core لتتبع إغلاق الطلب بعد تسعيره ومنع تعديله لاحقاً
    public bool IsPriced { get; private set; }

    // عرض قائمة عناصر الطلب للقراءة فقط (IReadOnlyCollection) لإجبار أي كود على استخدام دالة AddItem المنضبطة
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    // مُنشئ فارغ خاص يستخدمه EF Core فقط عند قراءة الطلبات من قاعدة البيانات دون السماح بإنشاء طلبات عشوائية
    private Order()
    {
    }

    // دالة مصنع عامة (Factory Method) لإنشاء طلب جديد بوقت الإنشاء الحالي بتوقيت UTC وبحالة ابتدائية غير مُسعَّرة
    public static Order Create()
    {
        // إنشاء كائن الطلب وضبط وقت إنشائه بتوقيت UTC وإرجاعه للمستدعي
        return new Order
        {
            // تعيين التوقيت العالمي الموحد لحظة إنشاء الطلب
            CreatedAt = DateTime.UtcNow,

            // تعيين الحالة الابتدائية كطلب غير مُسعَّر بعد ليُسمح بإضافة الأصناف إليه
            IsPriced = false
        };
    }

    // دالة لإضافة صنف إلى الطلب مع حماية دورة الحياة والتحقق من صلاحية السعر وتطابقه ودمج الكميات بأمان
    public void AddItem(int menuItemId, int quantity, decimal unitPrice)
    {
        // منع إضافة أو تعديل أي عنصر إذا كان الطلب قد تم تسعيره بالفعل حتى لا تصبح الإجماليات قديمة وغير متطابقة
        if (IsPriced)
        {
            // رمي استثناء حالة غير صالحة لحماية اتساق الفاتورة بعد التسعير
            throw new InvalidOperationException("Cannot add items to an order after pricing has been applied.");
        }

        // التحقق من أن سعر الوحدة أكبر من صفر قبل محاولة الدمج أو الإنشاء حتى لا يُقبل سعر فاسد لسطر موجود
        if (unitPrice <= 0)
        {
            // رمي استثناء عند تمرير سعر وحدة صفري أو سالب
            throw new ArgumentException("Unit price must be greater than zero.", nameof(unitPrice));
        }

        // التحقق من عدم تجاوز سعر الوحدة للحد الأقصى المعتمد قبل الدمج أو الإنشاء
        if (unitPrice > MenuItem.MaxPrice)
        {
            // رمي استثناء إذا تجاوز سعر الوحدة الحد الأعلى المسموح به
            throw new ArgumentException($"Unit price cannot exceed {MenuItem.MaxPrice}.", nameof(unitPrice));
        }

        // التحقق من التزام سعر الوحدة بدقة منزلتين عشريتين فقط قبل الدمج أو الإنشاء
        if (decimal.Round(unitPrice, 2) != unitPrice)
        {
            // رمي استثناء إذا احتوى سعر الوحدة على أكثر من منزلتين عشريتين
            throw new ArgumentException("Unit price cannot have more than 2 decimal places.", nameof(unitPrice));
        }

        // البحث عما إذا كان الصنف نفسه مضافاً مسبقاً في قائمة عناصر هذا الطلب
        var existingItem = _items.FirstOrDefault(i => i.MenuItemId == menuItemId);

        // التحقق مما إذا تم العثور على الصنف مسبقاً داخل الطلب
        if (existingItem is not null)
        {
            // التحقق من تطابق سعر الوحدة الجديد مع السعر المحفوظ في السطر الموجود لمنع دمج سطرين بأسعار مختلفة
            if (existingItem.UnitPrice != unitPrice)
            {
                // رمي استثناء يرفض دمج الصنف المكرر إذا اختلف سعر وحدته عن السعر المسجل في الطلب
                throw new InvalidOperationException("Cannot merge duplicate menu items with different unit prices.");
            }

            // دمج الكمية الجديدة بأمان مع السطر الموجود بعد التحقق من تطابق السعر
            existingItem.IncreaseQuantity(quantity);

            // إنهاء الدالة بعد الدمج بنجاح
            return;
        }

        // إنشاء سطر طلب جديد مع تطبيق كافة قواعد التحقق داخل مُنشئ OrderItem
        var newItem = new OrderItem(menuItemId, quantity, unitPrice);

        // إضافة السطر الجديد الصالح إلى القائمة الداخلية المحمية
        _items.Add(newItem);
    }

    // دالة مساعدة تحسب المجموع الفرعي الفعلي مباشرة من مجموع أسطر الطلب (OrderItem.LineTotal) كمصدر حقيقة وحيد
    public decimal CalculateSubtotal()
    {
        // جمع قيمة كل سطر وتقريب الناتج إلى منزلتين عشريتين بدقة مالية
        return decimal.Round(_items.Sum(i => i.LineTotal), 2, MidpointRounding.AwayFromZero);
    }

    // دالة التسعير المبسّطة؛ تستقبل الخصم فقط وتحسب Subtotal وTotal داخلياً لضمان استحالة تمرير إجماليات متناقضة
    public void ApplyPricing(decimal discount)
    {
        // منع إعادة تطبيق التسعير مرتين على نفس الطلب لضمان ثبات الفاتورة النهائية
        if (IsPriced)
        {
            // رمي استثناء إذا تم استدعاء التسعير مسبقاً لهذا الطلب
            throw new InvalidOperationException("Pricing has already been applied to this order.");
        }

        // منع تسعير طلب فارغ لا يحتوي على أي أصناف لحماية النظام من فواتير فارغة
        if (_items.Count == 0)
        {
            // رمي استثناء يوضح أن الطلب يجب أن يحتوي على عنصر واحد على الأقل قبل التسعير
            throw new InvalidOperationException("Cannot apply pricing to an empty order.");
        }

        // حساب المجموع الفرعي الفعلي من عناصر الطلب نفسها بدلاً من الوثوق بقيمة قادمة من الخارج
        var calculatedSubtotal = CalculateSubtotal();

        // التحقق من أن الخصم ليس سالباً ولا يتجاوز المجموع الفرعي الفعلي للطلب
        if (discount < 0 || discount > calculatedSubtotal)
        {
            // رمي استثناء لحماية الفاتورة من خصم سالب أو أكبر من قيمة الطلب
            throw new ArgumentException("Discount must be between 0 and the subtotal.", nameof(discount));
        }

        // التحقق من التزام قيمة الخصم بدقة منزلتين عشريتين فقط وفق سياسة النظام الموحدة
        if (decimal.Round(discount, 2) != discount)
        {
            // رمي استثناء إذا احتوى الخصم على أكثر من منزلتين عشريتين
            throw new ArgumentException("Discount cannot have more than 2 decimal places.", nameof(discount));
        }

        // حساب الإجمالي النهائي داخلياً بطرح الخصم من المجموع الفرعي وتقريبه لمنزلتين عشريتين
        var calculatedTotal = decimal.Round(calculatedSubtotal - discount, 2, MidpointRounding.AwayFromZero);

        // حفظ المجموع الفرعي المحسوب من العناصر
        Subtotal = calculatedSubtotal;

        // حفظ قيمة الخصم المحققة
        Discount = discount;

        // حفظ الإجمالي النهائي المحسوب داخلياً
        Total = calculatedTotal;

        // تثبيت حالة التسعير في الخاصية القابلة للحفظ بقاعدة البيانات لمنع أي تعديل لاحق حتى بعد إعادة تحميل الطلب
        IsPriced = true;
    }
}