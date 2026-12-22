using MiniStock.API.Extensions;
using MiniStock.API.Middleware;
using MiniStock.Infrastructure;

const string AngularCorsPolicyName = "AngularDevPolicy";

var builder = WebApplication.CreateBuilder(args);

// تسجيل خدمات البنية التحتية وقاعدة بيانات SQLite عبر طبقة Infrastructure
// مع إبقاء Program.cs معزولاً تماماً عن AppDbContext و Microsoft.EntityFrameworkCore.
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("DefaultConnection"));

// تسجيل خدمات الأعمال وتوحيد استجابات أخطاء ربط النموذج (Model Binding / JSON) بصيغة ProblemDetails.
builder.Services.AddApplicationServices();
builder.Services.AddControllers();
builder.Services.ConfigureUnifiedValidationProblemDetails();

// تطبيع قائمة النطاقات المسموح بها في CORS: تصفية الفراغ وإزالة الشرطة المائلة الأخيرة والتكرار.
var allowedOrigins = (builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>())
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .Select(origin => origin.Trim().TrimEnd('/'))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

// سياسة CORS مقيّدة بالنطاقات المحددة فقط (بدون AllowAnyOrigin المفتوح وبدون AllowCredentials).
builder.Services.AddCors(options =>
{
    options.AddPolicy(AngularCorsPolicyName, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

builder.Services.AddOpenApi();

var app = builder.Build();

// تهيئة قاعدة البيانات آلياً (تطبيق الترحيلات المعلّقة + تفعيل WAL + زرع البيانات الأولية إن كان الجدول فارغاً).
await app.Services.InitializeDatabaseAsync();

// 1) الوسيط المركزي للأخطاء أولاً حتى يلتقط أخطاء كامل خط الأنابيب ويوحّد الاستجابة كـ ProblemDetails.
app.UseMiddleware<ExceptionHandlingMiddleware>();

// 2) تفعيل OpenAPI في بيئة التطوير فقط.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// 3) حصر إعادة التوجيه إلى HTTPS خارج بيئة التطوير حتى لا تتعثر طلبات Angular المحلية أو طلبات CORS OPTIONS.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// 4) تفعيل CORS قبل UseAuthorization و MapControllers لمعالجة طلبات preflight بشكل صحيح.
app.UseCors(AngularCorsPolicyName);

// 5) التفويض ثم توجيه الـ Controllers.
app.UseAuthorization();
app.MapControllers();

app.Run();
