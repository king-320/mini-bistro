// استيراد الاستثناءات المخصصة لرمي أخطاء التحقق (400) عند وجود عناصر غير صالحة أو غير متاحة
using MiniBistro.Application.Common.Exceptions;
// استيراد كائنات نقل بيانات الطلبات (CreateOrderRequest و OrderDto)
using MiniBistro.Application.DTOs.Orders;
// استيراد واجهات المستودعات للتعامل مع الأصناف والطلبات دون الاعتماد على EF Core
using MiniBistro.Application.Interfaces.Repositories;
// استيراد واجهة خدمة الطلبات لتنفيذ العقد المعتمد
using MiniBistro.Application.Interfaces.Services;
// استيراد مكونات محرك التسعير لحساب Subtotal والخصم والإجمالي على الخادم
using MiniBistro.Application.Pricing;
// استيراد كيانات Domain (Order, OrderItem, MenuItem)
using MiniBistro.Domain.Entities;

// تعريف نطاق الأسماء للخدمات داخل طبقة Application
namespace MiniBistro.Application.Services;

// تنفيذ خدمة الطلبات المسؤولة عن التحقق من عناصر الطلب وحساب الأسعار والخصم على الخادم وحفظ الطلبات واسترجاعها
public class OrderService : IOrderService
{
    // مرجع خاص لمستودع أصناف القائمة لجلب الأسعار الحقيقية وحالة التوفر من قاعدة البيانات
    private readonly IMenuItemRepository _menuItemRepository;

    // مرجع خاص لمستودع الطلبات لحفظ الطلبات الجديدة واسترجاع السجل التاريخي
    private readonly IOrderRepository _orderRepository;

    // مرجع خاص لمحرك التسعير لحساب الإجماليات والخصم وفق قاعدة المطعم
    private readonly IPricingCalculator _pricingCalculator;

    // مُنشئ الخدمة يستقبل الاعتماديات الثلاث عبر Dependency Injection
    public OrderService(
        IMenuItemRepository menuItemRepository,
        IOrderRepository orderRepository,
        IPricingCalculator pricingCalculator)
    {
        // حفظ مرجع مستودع القائمة والتأكد من عدم كونه null
        _menuItemRepository = menuItemRepository ?? throw new ArgumentNullException(nameof(menuItemRepository));

        // حفظ مرجع مستودع الطلبات والتأكد من عدم كونه null
        _orderRepository = orderRepository ?? throw new ArgumentNullException(nameof(orderRepository));

        // حفظ مرجع محرك التسعير والتأكد من عدم كونه null
        _pricingCalculator = pricingCalculator ?? throw new ArgumentNullException(nameof(pricingCalculator));
    }

    // إنشاء طلب جديد بعد التحقق الصارم من العناصر وجلب الأسعار من قاعدة البيانات وتطبيق قاعدة التسعير
    public async Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        // التحقق من أن الطلب وقائمة عناصره ليست null وليست فارغة وفق قاعدة منع الطلب الفارغ
        if (request is null || request.Items is null || request.Items.Count == 0)
        {
            // رمي استثناء تحقق (400) يوضح أن الطلب يجب أن يحتوي على عنصر واحد على الأقل
            throw new AppValidationException("Order must contain at least one item.");
        }

        // قاموس مؤقت لتجميع الكميات لكل معرّف صنف والتحقق من عدم تجاوز الحد الأقصى حتى لو تكرر الصنف في الطلب
        var aggregatedQuantities = new Dictionary<int, int>();

        // المرور على جميع الأسطر المرسلة للتحقق من صلاحية كل سطر قبل استعلام قاعدة البيانات
        foreach (var line in request.Items)
        {
            // التحقق من أن السطر نفسه داخل القائمة ليس null
            if (line is null)
            {
                // رمي استثناء تحقق (400) إذا احتوت القائمة على عنصر فارغ
                throw new AppValidationException("Order items cannot contain null entries.");
            }

            // التحقق من أن معرّف الصنف رقم موجب صالح
            if (line.MenuItemId <= 0)
            {
                // رمي استثناء تحقق (400) عند تمرير معرّف صنف غير صالح
                throw new AppValidationException($"Invalid menu item ID: {line.MenuItemId}.");
            }

            // التحقق من أن الكمية 1 على الأقل وفق قاعدة المهمة
            if (line.Quantity < 1)
            {
                // رمي استثناء تحقق (400) يمنع الكميات الأقل من 1
                throw new AppValidationException($"Quantity for menu item {line.MenuItemId} must be at least 1.");
            }

            // التحقق من عدم تجاوز كمية السطر الواحد للحد الأقصى المعتمد (1000)
            if (line.Quantity > OrderItem.MaxQuantity)
            {
                // رمي استثناء تحقق (400) يوضح الحد الأقصى المسموح به للكمية
                throw new AppValidationException($"Quantity for menu item {line.MenuItemId} cannot exceed {OrderItem.MaxQuantity}.");
            }

            // التحقق مما إذا كان الصنف قد ورد مسبقاً في نفس الطلب لتجميع كميته وفحص الحد الأقصى الإجمالي
            if (aggregatedQuantities.TryGetValue(line.MenuItemId, out var existingQty))
            {
                // استخدام long لتجنب أي overflow أثناء التحقق من تجاوز الحد الأقصى للكمية المدمجة
                long combinedQty = (long)existingQty + line.Quantity;

                // رفض الطلب إذا تجاوز مجموع الكميات لنفس الصنف الحد الأقصى المسموح به (1000)
                if (combinedQty > OrderItem.MaxQuantity)
                {
                    // رمي استثناء تحقق (400) واضح بدلاً من حدوث استثناء غير معالج في Domain
                    throw new AppValidationException($"Total quantity for menu item {line.MenuItemId} cannot exceed {OrderItem.MaxQuantity}.");
                }

                // تحديث الكمية المجمّعة للصنف
                aggregatedQuantities[line.MenuItemId] = (int)combinedQty;
            }
            else
            {
                // تسجيل الكمية الأولى لهذا الصنف
                aggregatedQuantities[line.MenuItemId] = line.Quantity;
            }
        }

        // استخراج قائمة المعرّفات المميزة (Distinct) لجلبها من قاعدة البيانات في استعلام واحد وتجنب مشكلة N+1
        var distinctMenuItemIds = aggregatedQuantities.Keys.ToList();

        // جلب جميع الأصناف المطلوبة دفعة واحدة من قاعدة البيانات في قاموس مفهرس بالمعرّف
        var menuItemsById = await _menuItemRepository.GetByIdsAsync(distinctMenuItemIds, cancellationToken);

        // التحقق من وجود كل صنف مطلوب في قاعدة البيانات ومن كونه متاحاً للبيع حالياً
        foreach (var menuItemId in distinctMenuItemIds)
        {
            // محاولة العثور على الصنف في النتائج المسترجعة من قاعدة البيانات
            if (!menuItemsById.TryGetValue(menuItemId, out var menuItem))
            {
                // رمي استثناء تحقق (400) وفق قواعد المهمة عند طلب صنف غير موجود
                throw new AppValidationException($"Menu item with ID {menuItemId} does not exist.");
            }

            // التحقق من أن الصنف متاح للطلب حالياً (IsAvailable == true)
            if (!menuItem.IsAvailable)
            {
                // رمي استثناء تحقق (400) وفق قواعد المهمة عند طلب صنف غير متاح
                throw new AppValidationException($"Menu item '{menuItem.Name}' (ID: {menuItemId}) is currently unavailable.");
            }
        }

        // إنشاء كائن الطلب الجديد باستخدام دالة المصنع Order.Create() التي تضبط وقت الإنشاء بتوقيت UTC
        var order = Order.Create();

        // إضافة كل صنف إلى كيان الطلب باستخدام السعر الحقيقي المجلوب من قاعدة البيانات وليس من العميل
        foreach (var (menuItemId, totalQuantity) in aggregatedQuantities)
        {
            // قراءة بيانات الصنف المعتمدة من القاموس المسترجع من قاعدة البيانات
            var menuItem = menuItemsById[menuItemId];

            // إضافة الصنف وسعره الحقيقي إلى الطلب (يقوم Domain بالتحقق الإضافي وحماية الحالة)
            order.AddItem(menuItem.Id, totalQuantity, menuItem.Price);
        }

        // بناء قائمة أسطر التسعير (PricingLine) من عناصر الطلب الفعلية لتمريرها لمحرك التسعير
        var pricingLines = order.Items
            .Select(item =>
            {
                // استرجاع الصنف لمعرفة تصنيفه (Food أو Drink) لتطبيق قاعدة خصم الطعام فقط
                var menuItem = menuItemsById[item.MenuItemId];

                // إنشاء سطر تسعير يحمل التصنيف والسعر التاريخي والكمية
                return new PricingLine(menuItem.Category, item.UnitPrice, item.Quantity);
            })
            .ToList();

        // حساب Subtotal والخصم والإجمالي النهائي على الخادم عبر محرك التسعير المستقل
        var pricingResult = _pricingCalculator.Calculate(pricingLines);

        // تطبيق قيمة الخصم المحسوبة على كيان Order ليحسب Subtotal وTotal داخلياً ويقفل الطلب ضد التعديل
        order.ApplyPricing(pricingResult.Discount);

        // إضافة الطلب الكامل وعناصره إلى مستودع الطلبات
        await _orderRepository.AddAsync(order, cancellationToken);

        // حفظ الطلب وعناصره في قاعدة البيانات كوحدة عمل واحدة متكاملة (Atomic Transaction)
        await _orderRepository.SaveChangesAsync(cancellationToken);

        // تحويل الطلب المحفوظ إلى OrderDto مع أسماء الأصناف وتصنيفاتها وإرجاعه للواجهة
        return MapToDto(order, menuItemsById);
    }

    // استرجاع جميع الطلبات السابقة مرتبة من الأحدث إلى الأقدم مع عناصرها وإجمالياتها
    public async Task<IReadOnlyList<OrderDto>> GetOrdersAsync(CancellationToken cancellationToken = default)
    {
        // جلب جميع الطلبات من المستودع شاملة العناصر والأصناف المرتبطة مرتبة من الأحدث للأقدم
        var orders = await _orderRepository.GetAllWithItemsNewestFirstAsync(cancellationToken);

        // تحويل كل كيان Order إلى سجل OrderDto للعرض في شاشة الطلبات
        return orders
            .Select(order => MapToDto(order, menuItemsById: null))
            .ToList();
    }

    // دالة مساعدة خاصة لتحويل كيان Order إلى OrderDto سواء من قاموس الأصناف المباشر أو من خاصية التنقل MenuItem
    private static OrderDto MapToDto(Order order, IReadOnlyDictionary<int, MenuItem>? menuItemsById)
    {
        // تحويل كل سطر OrderItem إلى OrderItemDto مع استخراج اسم الصنف وتصنيفه
        var itemDtos = order.Items
            .Select(item =>
            {
                // محاولة الحصول على الصنف من خاصية التنقل أو من القاموس الممرر عند إنشاء الطلب
                MenuItem? resolvedMenuItem = item.MenuItem;

                // إذا كانت خاصية التنقل فارغة بعد الحفظ المباشر نستخرج الصنف من القاموس
                if (resolvedMenuItem is null && menuItemsById is not null)
                {
                    // محاولة قراءة الصنف من القاموس بواسطة المعرّف
                    menuItemsById.TryGetValue(item.MenuItemId, out resolvedMenuItem);
                }

                // استخراج اسم الصنف أو وضع نص احتياطي واضح في حال عدم توفره
                var itemName = resolvedMenuItem?.Name ?? $"Item #{item.MenuItemId}";

                // استخراج تصنيف الصنف كنص ("Food" أو "Drink")
                var itemCategory = resolvedMenuItem?.Category.ToString() ?? string.Empty;

                // إنشاء سجل OrderItemDto التفصيلي للسطر
                return new OrderItemDto(
                    item.Id,
                    item.MenuItemId,
                    itemName,
                    itemCategory,
                    item.Quantity,
                    item.UnitPrice,
                    item.LineTotal);
            })
            .ToList();

        // إنشاء وإرجاع سجل OrderDto الكامل للفاتورة
        return new OrderDto(
            order.Id,
            order.CreatedAt,
            order.Subtotal,
            order.Discount,
            order.Total,
            itemDtos);
    }
}