// استيراد خصائص وحدات التحكم وطرق HTTP وتوثيق رموز الاستجابة القياسية
using Microsoft.AspNetCore.Mvc;
// استيراد كائنات نقل بيانات الطلبات (CreateOrderRequest و OrderDto) من طبقة Application
using MiniBistro.Application.DTOs.Orders;
// استيراد واجهة خدمة الطلبات للربط عبر Dependency Injection دون الاعتماد المباشر على Repository أو DbContext
using MiniBistro.Application.Interfaces.Services;

// تعريف نطاق الأسماء لوحدات التحكم داخل طبقة MiniBistro.API
namespace MiniBistro.API.Controllers;

// تفعيل سلوكيات REST API القياسية وتحديد المسار الأساسي لجميع نقاط نهاية الطلبات
[ApiController]
[Route("api/orders")]
public class OrdersController : ControllerBase
{
    // مرجع خاص للقراءة فقط لواجهة خدمة الطلبات؛ يضمن فصل طبقة API عن منطق التسعير والخصم وقاعدة البيانات
    private readonly IOrderService _orderService;

    // حقن IOrderService عبر Constructor Injection مع الحماية من تمرير قيمة فارغة
    public OrdersController(IOrderService orderService)
    {
        // التحقق من توفر الخدمة المحقونة قبل حفظها
        _orderService = orderService
            ?? throw new ArgumentNullException(nameof(orderService));
    }

    // 1. إنشاء طلب جديد وحساب الأسعار والخصم على الخادم وإرجاع 201 Created مع تفاصيل الفاتورة الكاملة
    [HttpPost]
    [ProducesResponseType(typeof(OrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderDto>> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken = default)
    {
        // تفويض التحقق من الأصناف وتوفرها والكميات وحساب الأسعار والخصومات والحفظ إلى طبقة Application
        // أي استثناء (AppValidationException أو NotFoundException) يُعالَج تلقائياً في ExceptionHandlingMiddleware
        var createdOrder = await _orderService.CreateOrderAsync(
            request,
            cancellationToken);

        // إرجاع 201 Created مع تفاصيل الطلب المنشأ (دون رابط Location وهمي لعدم وجود نقطة GET /api/orders/{id})
        return StatusCode(StatusCodes.Status201Created, createdOrder);
    }

    // 2. جلب سجل جميع الطلبات السابقة مرتبة من الأحدث إلى الأقدم مع تفاصيل أصنافها وإجمالياتها (200 OK)
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetOrders(
        CancellationToken cancellationToken = default)
    {
        // تفويض جلب الطلبات وترتيبها وتحويلها إلى DTOs إلى طبقة Application عبر IOrderService
        var orders = await _orderService.GetOrdersAsync(cancellationToken);

        // إرجاع قائمة الطلبات مع رمز الحالة 200 OK
        return Ok(orders);
    }
}