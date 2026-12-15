// استيراد وسيط معالجة الأخطاء المركزي لتسجيله في بداية مسار الطلبات
using MiniBistro.API.Middleware;
// استيراد دالة التوسعة AddApplication لتسجيل خدمات منطق الأعمال ومحرك التسعير
using MiniBistro.Application;
// استيراد دالة التوسعة AddInfrastructure لتسجيل قاعدة البيانات والمستودعات
using MiniBistro.Infrastructure;
// استيراد سياق قاعدة البيانات لاستخدامه عند تشغيل الترحيلات والبذر الأولي عند الإقلاع
using MiniBistro.Infrastructure.Persistence;
// استيراد فئة البذر الأولي DatabaseSeeder لتطبيق Migrations وإضافة الأصناف الافتراضية
using MiniBistro.Infrastructure.Persistence.Seeding;

// إنشاء مُنشئ تطبيق الويب (WebApplicationBuilder) لتهيئة الخدمات والإعدادات
var builder = WebApplication.CreateBuilder(args);

// قراءة سلسلة الاتصال المسماة DefaultConnection من ملف appsettings.json أو رمي خطأ واضح إذا كانت مفقودة
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

// تسجيل خدمات طبقة Application (PricingCalculator, MenuService, OrderService) في حاوية DI
builder.Services.AddApplication();

// تسجيل خدمات طبقة Infrastructure (ApplicationDbContext مع SQLite والمستودعات) في حاوية DI
builder.Services.AddInfrastructure(connectionString);

// تسجيل دعم وحدات التحكم (Controllers) لمعالجة نقاط نهاية REST API
builder.Services.AddControllers();

// تسجيل خدمات التفويض (Authorization) المطلوبة لعمل الوسيط app.UseAuthorization() عند التشغيل
builder.Services.AddAuthorization();

// إعداد سياسة CORS للسماح لتطبيق Angular المحلي (منفذ 4200) بالاتصال بالخادم أثناء التطوير
builder.Services.AddCors(options =>
{
    // تعريف سياسة مسماة AllowAngularDev لتقييد الوصول بالنطاق المحلي المعتمد
    options.AddPolicy("AllowAngularDev", policy =>
    {
        // السماح بالطلبات القادمة من خادم تطوير Angular الافتراضي مع أي ترويسات أو طرق HTTP
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// بناء كائن التطبيق النهائي بعد اكتمال تسجيل جميع الخدمات
var app = builder.Build();

// إنشاء نطاق خدمات صريح (Scope) عند بدء التشغيل لتطبيق الترحيلات وبذر البيانات الأولية مرة واحدة بأمان
using (var scope = app.Services.CreateScope())
{
    // استخراج نسخة ApplicationDbContext من النطاق المنشأ
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    // تطبيق الترحيلات المعلقة (MigrateAsync) وإدخال الأصناف الأولية غير المكررة
    await DatabaseSeeder.SeedAsync(dbContext);
}

// تسجيل معالج الأخطاء المركزي في بداية الـ Pipeline لالتقاط جميع الاستثناءات مع الحفاظ على ترويسات CORS
app.UseMiddleware<ExceptionHandlingMiddleware>();

// تفعيل سياسة CORS للسماح للواجهة الأمامية بالاتصال بنقاط النهاية
app.UseCors("AllowAngularDev");

// تفعيل وسيط التفويض القياسي في مسار معالجة الطلبات
app.UseAuthorization();

// ربط مسارات جميع وحدات التحكم (Controllers) لتوجيه طلبات HTTP إليها
app.MapControllers();

// نقطة اختبار مؤقتة للتحقق من معالجة خطأ 500 في ExceptionHandlingMiddleware (ستُحذف مباشرة بعد الاختبار)
app.MapGet("/__diagnostics/throw", () =>
{
    throw new InvalidOperationException("Sensitive internal test message.");
});

// تشغيل خادم الويب والبدء في استقبال الطلبات
app.Run();