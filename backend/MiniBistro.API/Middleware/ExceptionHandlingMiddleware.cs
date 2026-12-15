// استيراد ProblemDetails القياسي لتوحيد شكل استجابات الأخطاء في REST API
using Microsoft.AspNetCore.Mvc;
// استيراد الاستثناءات المخصصة من طبقة Application لتحويلها إلى رموز HTTP المناسبة
using MiniBistro.Application.Common.Exceptions;

// تعريف نطاق الأسماء للوسطاء (Middleware) داخل طبقة MiniBistro.API
namespace MiniBistro.API.Middleware;

// وسيط مركزي يلتقط الاستثناءات من كامل مسار الطلبات ويحوّلها إلى استجابات ProblemDetails موحدة وآمنة
public class ExceptionHandlingMiddleware
{
    // مرجع للوسيط التالي في مسار معالجة طلبات HTTP
    private readonly RequestDelegate _next;

    // مسجل السجلات (Logger) لتوثيق الأخطاء المتوقعة وغير المتوقعة في سجلات الخادم
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    // مُنشئ الوسيط يستقبل مفوّض الطلب التالي ومسجل السجلات عبر Dependency Injection
    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        // التحقق من أن مفوّض الطلب التالي ليس null
        _next = next ?? throw new ArgumentNullException(nameof(next));
        // التحقق من أن مسجل السجلات ليس null
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    // الدالة الرئيسية التي تمر عبرها جميع طلبات HTTP الواردة إلى التطبيق
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            // تمرير الطلب إلى بقية الوسطاء ووحدات التحكم (CORS -> Authorization -> Controllers)
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // تسجيل إلغاء الطلب من جهة العميل كحدث طبيعي دون تحويله إلى خطأ خادم 500 ودون كتابة أي استجابة
            _logger.LogInformation(
                "Request {Method} {Path} was cancelled by the client. TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier);
        }
        catch (Exception ex)
        {
            // إذا كانت الاستجابة قد بدأت بالفعل فلا يمكن استبدالها بـ ProblemDetails؛ نُسجّل الخطأ ونُعيد رميه للمضيف
            if (context.Response.HasStarted)
            {
                // توثيق الاستثناء مع الـ Stack Trace ثم إعادة رميه دون ابتلاعه
                _logger.LogError(
                    ex,
                    "An exception occurred after the response started for {Method} {Path}. TraceId: {TraceId}",
                    context.Request.Method,
                    context.Request.Path,
                    context.TraceIdentifier);

                // إعادة رمي الاستثناء الأصلي مع الحفاظ على Stack Trace كاملاً
                throw;
            }

            // معالجة الاستثناء وتحويله إلى استجابة ProblemDetails مناسبة ما دامت الاستجابة لم تبدأ بعد
            await HandleExceptionAsync(context, ex);
        }
    }

    // دالة مساعدة خاصة تصنّف الاستثناء وتسجله بالمستوى المناسب ثم تكتب استجابة ProblemDetails آمنة
    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        // تصنيف الاستثناء إلى (رمز الحالة، العنوان، نوع RFC، والرسالة الآمنة للعميل)
        var (statusCode, title, type, detail, isServerError) = exception switch
        {
            // أخطاء التحقق من المدخلات وقواعد الطلب -> 400 Bad Request
            AppValidationException validationEx => (
                StatusCodes.Status400BadRequest,
                "Bad Request",
                "https://tools.ietf.org/html/rfc9110#section-15.5.1",
                validationEx.Message,
                false),

            // أخطاء عدم العثور على المورد المطلوب -> 404 Not Found
            NotFoundException notFoundEx => (
                StatusCodes.Status404NotFound,
                "Not Found",
                "https://tools.ietf.org/html/rfc9110#section-15.5.5",
                notFoundEx.Message,
                false),

            // أخطاء التعارض مثل محاولة حذف صنف مرتبط بطلب سابق -> 409 Conflict
            ConflictException conflictEx => (
                StatusCodes.Status409Conflict,
                "Conflict",
                "https://tools.ietf.org/html/rfc9110#section-15.5.10",
                conflictEx.Message,
                false),

            // أي استثناء آخر غير متوقع -> 500 Internal Server Error برسالة عامة تخفي التفاصيل الداخلية و Stack Trace
            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "https://tools.ietf.org/html/rfc9110#section-15.6.1",
                "An unexpected error occurred while processing your request.",
                true)
        };

        // تسجيل الاستثناء مرة واحدة فقط بالمستوى المناسب (Error للأعطال غير المتوقعة، وWarning لأخطاء العميل)
        if (isServerError)
        {
            // تسجيل كامل تفاصيل الاستثناء والـ Stack Trace في سجلات الخادم للمطورين فقط
            _logger.LogError(
                exception,
                "Unhandled exception while processing {Method} {Path}. TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier);
        }
        else
        {
            // تسجيل خطأ الأعمال المتوقع كتحذير موجز دون تضخيم السجلات بـ Stack Trace غير لازم
            _logger.LogWarning(
                "Request {Method} {Path} failed with status {StatusCode}: {Message}. TraceId: {TraceId}",
                context.Request.Method,
                context.Request.Path,
                statusCode,
                exception.Message,
                context.TraceIdentifier);
        }

        // عدم محاولة الكتابة إذا كان العميل قد ألغى الاتصال قبل كتابة الاستجابة
        if (context.RequestAborted.IsCancellationRequested)
        {
            // الخروج الآمن دون كتابة استجابة لاتصال مُلغى
            return;
        }

        // بناء كائن ProblemDetails موحد يتضمن معرف التتبع TraceId لربط الخطأ بسجلات الخادم
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Type = type,
            Detail = detail,
            Instance = context.Request.Path.Value
        };

        // إضافة TraceId في الامتدادات لتسهيل تتبع الخطأ في السجلات دون كشف أي تفاصيل داخلية
        problemDetails.Extensions["traceId"] = context.TraceIdentifier;

        // تعيين رمز حالة HTTP مباشرة دون استدعاء Response.Clear() للحفاظ على ترويسات CORS المضافة في المسار
        context.Response.StatusCode = statusCode;

        // كتابة الاستجابة بصيغة application/problem+json القياسية
        await context.Response.WriteAsJsonAsync(
            problemDetails,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: context.RequestAborted);
    }
}