// تعريف نطاق الأسماء للاستثناءات المشتركة داخل طبقة Application
namespace MiniBistro.Application.Common.Exceptions;

// استثناء مخصص يُرمى عند تعارض عملية مع حالة البيانات (مثل محاولة حذف صنف مستخدم في طلب سابق)؛ تترجمه طبقة API إلى 409 Conflict
public class ConflictException : Exception
{
    // مُنشئ يستقبل رسالة توضح سبب التعارض ويمررها للفئة الأب Exception
    public ConflictException(string message) : base(message)
    {
    }
}