// تعريف نطاق الأسماء للاستثناءات المشتركة داخل طبقة Application لفصلها عن تفاصيل HTTP
namespace MiniBistro.Application.Common.Exceptions;

// استثناء مخصص يمثل أخطاء التحقق من صحة المدخلات أو قواعد الأعمال؛ تترجمه طبقة API لاحقاً إلى رمز 400 Bad Request
public class AppValidationException : Exception
{
    // مُنشئ يستقبل رسالة الخطأ الواضحة ويمررها للفئة الأب Exception لعرضها للمستخدم أو العميل
    public AppValidationException(string message) : base(message)
    {
    }
}