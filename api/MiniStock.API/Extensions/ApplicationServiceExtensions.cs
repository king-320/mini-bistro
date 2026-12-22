using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MiniStock.Application.Interfaces;
using MiniStock.Application.Services;

namespace MiniStock.API.Extensions;

/// <summary>
/// امتدادات تسجيل خدمات طبقة التطبيق وتوحيد استجابات أخطاء ربط النموذج (Model Binding / JSON)
/// بصيغة <see cref="ProblemDetails"/> قياسية، مع الحفاظ على <c>MiniStock.Application</c> بصفر حزم NuGet.
/// </summary>
public static class ApplicationServiceExtensions
{
    private const string ProblemJsonContentType = "application/problem+json";

    /// <summary>
    /// يسجّل خدمات الأعمال الثلاث (<c>ProductService</c>, <c>StockService</c>, <c>ValuationService</c>)
    /// بنطاق <c>Scoped</c> لتعمل مع نفس مثيل <c>IUnitOfWork</c> والمستودعات داخل كل طلب HTTP.
    /// </summary>
    /// <param name="services">مجموعة الخدمات التي تُبنى بها حاوية حقن الاعتماديات.</param>
    /// <returns>نفس كائن <see cref="IServiceCollection"/> لدعم الربط المتسلسل.</returns>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IStockService, StockService>();
        services.AddScoped<IValuationService, ValuationService>();

        return services;
    }

    /// <summary>
    /// يضبط <see cref="ApiBehaviorOptions.InvalidModelStateResponseFactory"/> لإعادة أخطاء
    /// JSON التالف أو ربط النموذج بنفس شكل <see cref="ProblemDetails"/> الموحّد (<c>application/problem+json</c>)
    /// مع <c>traceId</c> وقاموس <c>errors</c> بأسماء حقول <c>camelCase</c>.
    /// </summary>
    /// <param name="services">مجموعة الخدمات التي تُبنى بها حاوية حقن الاعتماديات.</param>
    /// <returns>نفس كائن <see cref="IServiceCollection"/> لدعم الربط المتسلسل.</returns>
    public static IServiceCollection ConfigureUnifiedValidationProblemDetails(this IServiceCollection services)
    {
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = actionContext =>
            {
                var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

                foreach (var entry in actionContext.ModelState)
                {
                    // نتجاهل أي إدخال لا يحمل أخطاء فعلية لتبقى الاستجابة نظيفة.
                    if (entry.Value is null || entry.Value.Errors.Count == 0)
                    {
                        continue;
                    }

                    var fieldName = NormalizeFieldName(entry.Key);
                    if (!errors.TryGetValue(fieldName, out var messages))
                    {
                        messages = new List<string>();
                        errors[fieldName] = messages;
                    }

                    foreach (var modelError in entry.Value.Errors)
                    {
                        var message = string.IsNullOrWhiteSpace(modelError.ErrorMessage)
                            ? "قيمة غير صالحة."
                            : modelError.ErrorMessage;
                        messages.Add(message);
                    }
                }

                var errorDictionary = errors.ToDictionary(
                    pair => pair.Key,
                    pair => pair.Value.ToArray(),
                    StringComparer.OrdinalIgnoreCase);

                var problemDetails = new ProblemDetails
                {
                    Title = "خطأ في صيغة أو بيانات الطلب",
                    Status = StatusCodes.Status400BadRequest,
                    Detail = "تعذّر قراءة الطلب أو التحقق من صحة الحقول المُرسلة.",
                    Instance = actionContext.HttpContext.Request.Path
                };

                problemDetails.Extensions["traceId"] =
                    Activity.Current?.Id ?? actionContext.HttpContext.TraceIdentifier;
                problemDetails.Extensions["errors"] = errorDictionary;

                var result = new BadRequestObjectResult(problemDetails);
                // نضبط نوع المحتوى صراحةً حتى لا تعود الاستجابة كـ application/json بدلاً من application/problem+json.
                result.ContentTypes.Add(ProblemJsonContentType);
                return result;
            };
        });

        return services;
    }

    /// <summary>
    /// يزيل بادئة <c>$.</c> ويحوّل المفتاح الفارغ أو <c>$</c> إلى <c>"body"</c>،
    /// ثم يطبّع مقاطع اسم الحقل إلى <c>camelCase</c> لتتطابق تماماً مع حقول Angular.
    /// </summary>
    private static string NormalizeFieldName(string rawKey)
    {
        var trimmed = rawKey?.Trim() ?? string.Empty;
        if (trimmed.StartsWith("$.", StringComparison.Ordinal))
        {
            trimmed = trimmed[2..];
        }

        if (string.IsNullOrEmpty(trimmed) || trimmed == "$")
        {
            return "body";
        }

        var segments = trimmed.Split('.', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < segments.Length; i++)
        {
            segments[i] = ToCamelCaseSegment(segments[i]);
        }

        return string.Join('.', segments);
    }

    /// <summary>
    /// يحوّل الحرف الأول فقط من المقطع إلى حرف صغير (مثال: <c>Lines[0]</c> → <c>lines[0]</c>).
    /// </summary>
    private static string ToCamelCaseSegment(string segment)
    {
        if (string.IsNullOrEmpty(segment) || char.IsLower(segment[0]))
        {
            return segment;
        }

        return char.ToLowerInvariant(segment[0]) + segment[1..];
    }
}
