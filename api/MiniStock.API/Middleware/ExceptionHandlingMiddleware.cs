using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using MiniStock.Application.Common.Exceptions;
using MiniStock.Domain.Costing;

namespace MiniStock.API.Middleware;

/// <summary>
/// وسيط مركزي (Middleware) لالتقاط جميع الاستثناءات في خط الأنابيب وتحويلها إلى استجابة
/// <see cref="ProblemDetails"/> موحّدة بصيغة <c>application/problem+json</c> دون تكرار معالجة الأخطاء في الـ Controllers.
/// يُسجَّل أولاً في <c>Program.cs</c> لضمان تغطية كامل الطلبات.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private const string ProblemJsonContentType = "application/problem+json";
    private const int ClientClosedRequestStatusCode = 499;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    /// <summary>
    /// ينشئ الوسيط بحقن المندوب التالي في خط الأنابيب ومسجّل الأحداث.
    /// </summary>
    /// <param name="next">المكوّن التالي في خط أنابيب ASP.NET Core.</param>
    /// <param name="logger">مسجّل الأحداث لتوثيق الأخطاء المتوقعة وغير المتوقعة.</param>
    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(logger);

        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// ينفّذ الطلب ويلتقط أي إلغاء من العميل أو استثناء لتحويله إلى استجابة HTTP مناسبة وموحّدة.
    /// </summary>
    /// <param name="context">سياق طلب HTTP الحالي.</param>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // إلغاء الطلب من قِبل العميل ليس خطأ خادم 500؛ نكتفي بتسجيل Information وضبط 499 دون جسم JSON.
            _logger.LogInformation(
                "تم إلغاء الطلب من قِبل العميل: {Method} {Path}",
                context.Request.Method,
                context.Request.Path);

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = ClientClosedRequestStatusCode;
            }
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    /// <summary>
    /// يربط نوع الاستثناء برمز HTTP المناسب ويبني استجابة <see cref="ProblemDetails"/> آمنة وموحّدة.
    /// </summary>
    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, detail, errors, isServerError) = MapException(exception);

        if (isServerError)
        {
            // نسجّل الاستثناء الكامل داخلياً فقط للتحقيق، بينما لا يُسرَّب أي StackTrace أو مسار للعميل.
            _logger.LogError(
                exception,
                "حدث خطأ داخلي غير متوقع أثناء معالجة الطلب: {Method} {Path}",
                context.Request.Method,
                context.Request.Path);
        }
        else
        {
            _logger.LogInformation(
                "انتهى الطلب بحالة {StatusCode} ({Title}): {Method} {Path} — {Detail}",
                statusCode,
                title,
                context.Request.Method,
                context.Request.Path,
                detail);
        }

        if (context.Response.HasStarted)
        {
            _logger.LogWarning(
                "تعذّر كتابة استجابة الخطأ لأن الاستجابة بدأت بالفعل للطلب: {Method} {Path}",
                context.Request.Method,
                context.Request.Path);
            return;
        }

        var problemDetails = new ProblemDetails
        {
            Title = title,
            Status = statusCode,
            Detail = detail,
            Instance = context.Request.Path
        };

        problemDetails.Extensions["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier;

        if (errors is not null)
        {
            problemDetails.Extensions["errors"] = errors;
        }

        // حفظ ترويسات CORS (Access-Control-* و Vary) التي وضعها UseCors قبل مسح الاستجابة؛
        // حتى يتمكن متصفح Angular من قراءة استجابات ProblemDetails (400/404/409/500) دون خطأ CORS.
        // لا تُضاف أي ترويسات لنطاقات غير مسموح بها أصلاً — فقط إعادة ما كان موجوداً.
        var preservedHeaders = new List<KeyValuePair<string, StringValues>>();
        foreach (var header in context.Response.Headers)
        {
            if (header.Key.StartsWith("Access-Control-", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(header.Key, "Vary", StringComparison.OrdinalIgnoreCase))
            {
                preservedHeaders.Add(header);
            }
        }

        context.Response.Clear();

        foreach (var header in preservedHeaders)
        {
            context.Response.Headers[header.Key] = header.Value;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = ProblemJsonContentType;

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(problemDetails, JsonOptions),
            CancellationToken.None);
    }

    /// <summary>
    /// يترجم كل استثناء نطاق أو تطبيق إلى رمز HTTP ورسالة آمنة وبيانات أخطاء اختيارية.
    /// </summary>
    private static (
        int StatusCode,
        string Title,
        string Detail,
        IReadOnlyDictionary<string, string[]>? Errors,
        bool IsServerError) MapException(Exception exception) =>
        exception switch
        {
            // أخطاء التحقق المجمّعة تُعاد بحالة 400 مع قاموس errors لعرض كل رسالة تحت حقلها في الواجهة.
            AppValidationException validationEx => (
                StatusCodes.Status400BadRequest,
                "خطأ في التحقق من البيانات",
                validationEx.Message,
                validationEx.Errors,
                false),

            // فرق الجرد الصفري يُعاد بحالة 400 مع ربط الرسالة بحقل countedQuantity لتسهيل العرض في نافذة الجرد.
            ZeroAdjustmentException zeroEx => (
                StatusCodes.Status400BadRequest,
                "لا يوجد فرق للتسوية",
                zeroEx.Message,
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["countedQuantity"] = new[] { zeroEx.Message }
                },
                false),

            // عدم وجود مورد في مسارات الاستعلام/التعديل/الحذف للمنتجات يُعاد بحالة 404.
            NotFoundException notFoundEx => (
                StatusCodes.Status404NotFound,
                "المورد غير موجود",
                notFoundEx.Message,
                null,
                false),

            // عدم كفاية الرصيد عند الصرف يُعاد بحالة 409 برسالة واضحة دون تسريب تفاصيل داخلية.
            InsufficientStockException stockEx => (
                StatusCodes.Status409Conflict,
                "الكمية المتاحة غير كافية",
                stockEx.Message,
                null,
                false),

            // تعارضات قواعد العمل والتزامن وتكرار الكود ومنع حذف منتج بحركات تُعاد بحالة 409.
            ConflictException conflictEx => (
                StatusCodes.Status409Conflict,
                "تعارض في البيانات",
                conflictEx.Message,
                null,
                false),

            // أي خطأ غير متوقع يُعاد بحالة 500 برسالة عامة آمنة فقط دون StackTrace أو تفاصيل SQLite.
            _ => (
                StatusCodes.Status500InternalServerError,
                "خطأ داخلي في الخادم",
                "حدث خطأ غير متوقع أثناء معالجة الطلب. يرجى المحاولة لاحقاً.",
                null,
                true)
        };
}
