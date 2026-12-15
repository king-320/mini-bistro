// تعريف نطاق الأسماء لكيانات طبقة Domain
namespace MiniBistro.Domain.Entities;

// تعريف كيان عنصر الطلب الذي يربط بين الطلب (Order) والصنف (MenuItem) مع حفظ الكمية والسعر التاريخي
public class OrderItem
{
    // ثابت عام يحدد الحد الأقصى المنطقي لكمية الصنف الواحد في الطلب لحماية النظام من الأرقام الضخمة وتجاوز السعة
    public const int MaxQuantity = 1000;

    // المعرّف الفريد لسطر الطلب (المفتاح الأساسي) ويديره النظام وقاعدة البيانات
    public int Id { get; private set; }

    // المفتاح الأجنبي الذي يربط هذا السطر بالطلب الأب (Order)؛ يعبئه EF Core تلقائياً عند الحفظ
    public int OrderId { get; private set; }

    // المفتاح الأجنبي الذي يشير إلى الصنف المطلوب في جدول MenuItems
    public int MenuItemId { get; private set; }

    // كمية الصنف المطلوبة في هذا السطر (يجب أن تكون بين 1 و MaxQuantity)
    public int Quantity { get; private set; }

    // سعر الوحدة وقت إنشاء الطلب؛ فائدته حفظ السعر التاريخي حتى لا تتغير الفواتير القديمة إذا تغير سعر الصنف لاحقاً
    public decimal UnitPrice { get; private set; }

    // خاصية تنقل نحو الطلب الأب لتعريف العلاقة Many-to-One مع Order في EF Core
    public Order? Order { get; private set; }

    // خاصية تنقل نحو الصنف لتعريف العلاقة Many-to-One مع MenuItem وجلب اسمه وتصنيفه عند الاستعلام
    public MenuItem? MenuItem { get; private set; }

    // خاصية محسوبة للقراءة فقط تُرجع إجمالي هذا السطر (سعر الوحدة × الكمية) بأمان تام ضمن حدود decimal
    public decimal LineTotal => UnitPrice * Quantity;

    // مُنشئ فارغ خاص يستخدمه EF Core فقط عند استرجاع البيانات من قاعدة البيانات
    private OrderItem()
    {
    }

    // مُنشئ داخلي (internal) يقصر إنشاء أسطر الطلب على طبقة Domain فقط (عبر Order) ويمنع إنشاءه مباشرة من المشاريع الأخرى
    internal OrderItem(int menuItemId, int quantity, decimal unitPrice)
    {
        // التحقق من أن معرّف الصنف رقم موجب صالح لتجنب ربط الطلب بمعرّف غير منطقي
        if (menuItemId <= 0)
        {
            // رمي استثناء عند تمرير معرّف صنف غير صالح
            throw new ArgumentException("Menu item ID must be greater than zero.", nameof(menuItemId));
        }

        // التحقق من أن الكمية 1 على الأقل وفق قاعدة المهمة التي تمنع الكميات الأقل من 1
        if (quantity < 1)
        {
            // رمي استثناء يمنع إنشاء سطر طلب بكمية صفرية أو سالبة
            throw new ArgumentException("Quantity must be at least 1.", nameof(quantity));
        }

        // التحقق من عدم تجاوز الكمية للحد الأقصى المسموح به في الطلب الواحد
        if (quantity > MaxQuantity)
        {
            // رمي استثناء يوضح الحد الأقصى المسموح به للكمية
            throw new ArgumentException($"Quantity cannot exceed {MaxQuantity}.", nameof(quantity));
        }

        // التحقق من أن سعر الوحدة أكبر من صفر لحماية حسابات الفاتورة من قيم غير منطقية
        if (unitPrice <= 0)
        {
            // رمي استثناء عند تمرير سعر وحدة صفري أو سالب
            throw new ArgumentException("Unit price must be greater than zero.", nameof(unitPrice));
        }

        // التحقق من عدم تجاوز سعر الوحدة للحد الأقصى المعتمد في MenuItem لحماية عملية الضرب في LineTotal من تجاوز السعة
        if (unitPrice > MenuItem.MaxPrice)
        {
            // رمي استثناء إذا تجاوز سعر الوحدة الحد الأعلى المسموح به
            throw new ArgumentException($"Unit price cannot exceed {MenuItem.MaxPrice}.", nameof(unitPrice));
        }

        // التحقق من التزام سعر الوحدة بدقة منزلتين عشريتين فقط وفق سياسة التسعير الموحدة
        if (decimal.Round(unitPrice, 2) != unitPrice)
        {
            // رمي استثناء إذا احتوى السعر على أكثر من منزلتين عشريتين
            throw new ArgumentException("Unit price cannot have more than 2 decimal places.", nameof(unitPrice));
        }

        // حفظ معرّف الصنف المرتبط بالسطر
        MenuItemId = menuItemId;

        // حفظ الكمية المعتمدة
        Quantity = quantity;

        // حفظ سعر الوحدة التاريخي الدقيق
        UnitPrice = unitPrice;
    }

    // دالة داخلية (internal) تسمح فقط لكيان Order بزيادة الكمية عند دمج صنف مكرر في نفس الطلب بأمان تام
    internal void IncreaseQuantity(int additionalQuantity)
    {
        // التأكد من أن الكمية المضافة موجبة (1 فأكثر) حتى لا تنقص الكمية أو تفسد بالخطأ
        if (additionalQuantity < 1)
        {
            // رمي استثناء إذا كانت الكمية المضافة غير صالحة
            throw new ArgumentException("Additional quantity must be at least 1.", nameof(additionalQuantity));
        }

        // تنفيذ الجمع داخل نطاق checked لرمي OverflowException فوراً إذا تجاوز الجمع الحد الأقصى لنوع int
        int updatedQuantity = checked(Quantity + additionalQuantity);

        // التحقق من أن إجمالي الكمية بعد الدمج لا يتجاوز الحد الأقصى المسموح به للصنف الواحد
        if (updatedQuantity > MaxQuantity)
        {
            // رمي استثناء يمنع تجاوز الحد الأقصى للكمية عند دمج الأسطر المتكررة
            throw new ArgumentException($"Total quantity for a single item cannot exceed {MaxQuantity}.", nameof(additionalQuantity));
        }

        // تحديث الكمية بالقيمة الآمنة والمحققة
        Quantity = updatedQuantity;
    }
}