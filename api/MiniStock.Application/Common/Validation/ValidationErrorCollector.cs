using MiniStock.Application.Common.Exceptions;

namespace MiniStock.Application.Common.Validation;

/// <summary>
/// أداة مساعدة لتجميع أخطاء التحقق لعدة حقول دفعةً واحدة ثم رمي <see cref="AppValidationException"/>
/// بدلاً من التوقف عند أول خطأ، مما يتيح للواجهة الأمامية عرض كل رسائل الحقول للمستخدم معاً.
/// </summary>
public sealed class ValidationErrorCollector
{
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// يشير إلى وجود خطأ تحقق واحد على الأقل داخل المجمّع.
    /// </summary>
    public bool HasErrors => _errors.Count > 0;

    /// <summary>
    /// يضيف رسالة خطأ لحقل محدد. عند تكرار نفس اسم الحقل (بغض النظر عن حالة الأحرف)
    /// تُضاف الرسالة الجديدة إلى قائمة رسائل الحقل دون الكتابة فوق الرسائل السابقة.
    /// </summary>
    /// <param name="field">اسم الحقل المرتبط بالخطأ.</param>
    /// <param name="message">رسالة الخطأ التوضيحية.</param>
    public void Add(string field, string message)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        var key = field.Trim();
        if (!_errors.TryGetValue(key, out var messages))
        {
            messages = new List<string>();
            _errors[key] = messages;
        }

        messages.Add(message);
    }

    /// <summary>
    /// يعيد لقطة جديدة للقراءة فقط من الأخطاء المجمّعة (مع نسخ كل مصفوفة داخلية عبر <c>ToArray()</c>)
    /// لضمان عدم تأثر حالة المجمّع الداخلية بأي تعديل خارجي.
    /// </summary>
    /// <returns>قاموس يربط كل حقل بنسخة جديدة من مصفوفة رسائل الخطأ الخاصة به.</returns>
    public IReadOnlyDictionary<string, string[]> ToDictionary()
    {
        var snapshot = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in _errors)
        {
            snapshot[entry.Key] = entry.Value.ToArray();
        }

        return snapshot.AsReadOnly();
    }

    /// <summary>
    /// يرمي <see cref="AppValidationException"/> حاملاً كل الأخطاء المجمّعة إذا وُجد خطأ واحد على الأقل.
    /// </summary>
    /// <param name="message">رسالة عامة اختيارية للاستثناء.</param>
    public void ThrowIfAny(string? message = null)
    {
        if (!HasErrors)
        {
            return;
        }

        var snapshot = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in _errors)
        {
            snapshot[entry.Key] = entry.Value.ToArray();
        }

        throw new AppValidationException(snapshot, message);
    }
}
