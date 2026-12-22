using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniStock.Application.Common.Exceptions;
using MiniStock.Application.Interfaces;
using MiniStock.Infrastructure.Persistence;

namespace MiniStock.Infrastructure.Repositories;

/// <summary>
/// تنفيذ وحدة العمل باستخدام Entity Framework Core و SQLite.
/// يضمن تنفيذ معاملات المخزون بصيغة <c>BEGIN IMMEDIATE</c> لمنع تصادم القراءة والكتابة المتزامن،
/// ويترجم أخطاء التزامن وقيود التعارض المعروفة إلى <see cref="ConflictException"/> دون تسريب تفاصيل قاعدة البيانات.
/// </summary>
public sealed class EfUnitOfWork : IUnitOfWork
{
    private const int SqliteConstraintErrorCode = 19;
    private const int SqliteConstraintUniqueExtendedCode = 2067;
    private const int SqliteConstraintForeignKeyExtendedCode = 787;

    private readonly AppDbContext _context;

    /// <summary>
    /// ينشئ وحدة العمل بحقن سياق قاعدة البيانات <see cref="AppDbContext"/>.
    /// </summary>
    /// <param name="context">سياق قاعدة البيانات الحالي للنطاق (Scope).</param>
    public EfUnitOfWork(AppDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    /// <inheritdoc />
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConflictException(
                "تم تعديل بيانات المنتج بواسطة عملية أخرى في نفس الوقت؛ يرجى إعادة المحاولة.")
            {
                Source = ex.Source
            };
        }
        catch (DbUpdateException ex) when (TryTranslateConflictException(ex, out var conflictException))
        {
            throw conflictException;
        }
    }

    /// <inheritdoc />
    public Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        return ExecuteInTransactionAsync(async ct =>
        {
            await operation(ct);
            return true;
        }, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        // تجنب فتح معاملة متداخلة إذا كانت هناك معاملة نشطة بالفعل على نفس السياق.
        if (_context.Database.CurrentTransaction is not null)
        {
            return await operation(cancellationToken);
        }

        // لا نستدعي Dispose على كائن الاتصال لأن AppDbContext يملكه؛ نغلقه فقط في finally إن فتحته هذه الدالة.
        var connection = _context.Database.GetDbConnection();
        var shouldCloseConnection = connection.State != ConnectionState.Open;

        if (shouldCloseConnection)
        {
            await _context.Database.OpenConnectionAsync(cancellationToken);
        }

        try
        {
            if (connection is SqliteConnection sqliteConnection)
            {
                // تمرير deferred: false يبدأ معاملة BEGIN IMMEDIATE مباشرةً في SQLite لحجز قفل الكتابة مبكراً
                // وتفادي فشل ترقية معاملة DEFERRED من قراءة إلى كتابة (SQLITE_BUSY) عند تزامن عمليات الصرف.
                await using var sqliteTransaction = sqliteConnection.BeginTransaction(deferred: false);
                await _context.Database.UseTransactionAsync(sqliteTransaction, cancellationToken);

                try
                {
                    var result = await operation(cancellationToken);
                    await sqliteTransaction.CommitAsync(cancellationToken);
                    return result;
                }
                catch
                {
                    await sqliteTransaction.RollbackAsync(CancellationToken.None);
                    throw;
                }
                finally
                {
                    await _context.Database.UseTransactionAsync(null, CancellationToken.None);
                }
            }

            // مسار احتياطي قياسي في حال تشغيل السياق على مزوّد قاعدة بيانات آخر غير SQLite.
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }
        finally
        {
            if (shouldCloseConnection)
            {
                await _context.Database.CloseConnectionAsync();
            }
        }
    }

    /// <summary>
    /// يترجم أخطاء قيود SQLite المعروفة فقط (تفرد <c>Products.Code</c> والمفتاح الأجنبي) إلى <see cref="ConflictException"/>.
    /// تبقى بقية أخطاء قاعدة البيانات كما هي حتى لا تُخفى أخطاء النظام الداخلية بالخطأ.
    /// </summary>
    private static bool TryTranslateConflictException(
        DbUpdateException exception,
        out ConflictException conflictException)
    {
        if (exception.InnerException is SqliteException sqliteEx &&
            sqliteEx.SqliteErrorCode == SqliteConstraintErrorCode)
        {
            var isUniqueCodeViolation =
                (sqliteEx.SqliteExtendedErrorCode == SqliteConstraintUniqueExtendedCode ||
                 sqliteEx.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase)) &&
                sqliteEx.Message.Contains("Products.Code", StringComparison.OrdinalIgnoreCase);

            if (isUniqueCodeViolation)
            {
                conflictException = new ConflictException("كود المنتج مستخدم بالفعل؛ يجب أن يكون كود المنتج فريداً.");
                return true;
            }

            var isForeignKeyViolation =
                sqliteEx.SqliteExtendedErrorCode == SqliteConstraintForeignKeyExtendedCode ||
                sqliteEx.Message.Contains("FOREIGN KEY constraint failed", StringComparison.OrdinalIgnoreCase);

            if (isForeignKeyViolation)
            {
                conflictException = new ConflictException(
                    "لا يمكن إتمام العملية لارتباط السجل ببيانات أخرى (مثل حركات مخزون مسجّلة).");
                return true;
            }
        }

        conflictException = null!;
        return false;
    }
}
