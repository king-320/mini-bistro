// استيراد كائنات نقل بيانات الطلبات (Request و Response DTOs)
using MiniBistro.Application.DTOs.Orders;

// تعريف نطاق الأسماء لواجهات الخدمات داخل طبقة Application
namespace MiniBistro.Application.Interfaces.Services;

// واجهة خدمة إدارة الطلبات؛ تمثل العقد الذي يستدعيه OrdersController لإنشاء الطلبات واستعراض سجلها
public interface IOrderService
{
    // التحقق من صحة عناصر الطلب وحساب الأسعار والخصم على الخادم وإنشاء الطلب وحفظه ثم إرجاع OrderDto
    Task<OrderDto> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);

    // استرجاع جميع الطلبات السابقة مرتبة من الأحدث إلى الأقدم مع تفاصيل أصنافها وإجمالياتها
    Task<IReadOnlyList<OrderDto>> GetOrdersAsync(CancellationToken cancellationToken = default);
}
