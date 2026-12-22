namespace MiniStock.Application.Interfaces;

/// <summary>
/// واجهة وحدة العمل لإدارة حفظ التغييرات والمعاملات الذرّية (All-or-Nothing)
/// مع إبقاء طبقة التطبيق معزولة تماماً عن EF Core و SQLite.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// يحفظ كل التغييرات المتتبّعة ويُترجم أخطاء التزامن وقيود التعارض المعروفة إلى <c>ConflictException</c>.
    /// </summary>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>عدد السجلات المتأثرة في قاعدة البيانات.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// ينفّذ عملية غير متزامنة داخل معاملة قاعدة بيانات فورية (BEGIN IMMEDIATE في SQLite)؛
    /// يعتمدها عند النجاح ويتراجع عنها بالكامل عند أي استثناء.
    /// </summary>
    /// <param name="operation">العملية المطلوب تنفيذها ذرّياً.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// ينفّذ عملية غير متزامنة تُرجع نتيجة داخل معاملة قاعدة بيانات فورية (BEGIN IMMEDIATE في SQLite)؛
    /// يعتمدها عند النجاح ويتراجع عنها بالكامل عند أي استثناء.
    /// </summary>
    /// <typeparam name="TResult">نوع القيمة المرجَعة من العملية.</typeparam>
    /// <param name="operation">العملية المطلوب تنفيذها ذرّياً.</param>
    /// <param name="cancellationToken">رمز إلغاء العملية غير المتزامنة.</param>
    /// <returns>النتيجة التي أعادتها العملية بعد اعتماد المعاملة.</returns>
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default);
}
