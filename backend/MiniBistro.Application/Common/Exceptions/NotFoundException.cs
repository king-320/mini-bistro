// تعريف نطاق الأسماء للاستثناءات المشتركة داخل طبقة Application
namespace MiniBistro.Application.Common.Exceptions;

// استثناء مخصص يُرمى عند البحث عن سجل غير موجود (مثل صنف بمعرّف غير موجود)؛ تترجمه طبقة API لاحقاً إلى 404 Not Found
public class NotFoundException : Exception
{
    // مُنشئ يستقبل رسالة توضح العنصر المفقود ويمررها للفئة الأب Exception
    public NotFoundException(string message) : base(message)
    {
    }
}
