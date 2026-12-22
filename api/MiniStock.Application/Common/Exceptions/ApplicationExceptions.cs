namespace MiniStock.Application.Common.Exceptions;

/// <summary>
/// استثناء يُرمى عند فشل التحقق من صحة مدخلات الطلب (حقل واحد أو عدة حقول معاً).
/// جرى اختيار الاسم <c>AppValidationException</c> لتجنب التعارض الاسمي مع
/// <c>System.ComponentModel.DataAnnotations.ValidationException</c>.
/// يبقى هذا الاستثناء معزولاً تماماً عن طبقة الويب وتُحوّله طبقة العرض لاحقاً إلى استجابة خطأ موحّدة.
/// </summary>
public sealed class AppValidationException : Exception
{
    private const string DefaultMessage = "فشل التحقق من صحة البيانات المُدخلة.";

    /// <summary>
    /// ينشئ استثناء تحقق يحتوي على قاموس أخطاء لعدة حقول دفعةً واحدة.
    /// ينسخ القاموس وكل مصفوفة داخلية بمقارن غير حساس لحالة الأحرف قبل تغليفه بـ <c>AsReadOnly()</c>
    /// لمنع أي تعديل خارجي على محتوى <see cref="Errors"/> بعد إنشاء الاستثناء.
    /// </summary>
    /// <param name="errors">قاموس يربط اسم كل حقل بقائمة رسائل التحقق الخاصة به.</param>
    /// <param name="message">رسالة عامة اختيارية تلخّص خطأ التحقق.</param>
    public AppValidationException(IDictionary<string, string[]> errors, string? message = null)
        : base(string.IsNullOrWhiteSpace(message) ? DefaultMessage : message)
    {
        ArgumentNullException.ThrowIfNull(errors);

        var merged = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        // دمج المفاتيح المتطابقة بغض النظر عن حالة الأحرف ونسخ الرسائل دفاعياً.
        foreach (var entry in errors)
        {
            var key = entry.Key.Trim();
            if (!merged.TryGetValue(key, out var list))
            {
                list = new List<string>();
                merged[key] = list;
            }

            if (entry.Value is not null)
            {
                list.AddRange(entry.Value);
            }
        }

        var copy = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in merged)
        {
            copy[entry.Key] = entry.Value.ToArray();
        }

        Errors = copy.AsReadOnly();
    }

    /// <summary>
    /// مُنشئ مختصر لرمي خطأ تحقق لحقل واحد برسالة واضحة.
    /// </summary>
    /// <param name="field">اسم الحقل الذي فشل التحقق منه.</param>
    /// <param name="errorMessage">رسالة الخطأ التفصيلية للحقل.</param>
    public AppValidationException(string field, string errorMessage)
        : base(errorMessage)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(field);
        ArgumentException.ThrowIfNullOrWhiteSpace(errorMessage);

        var copy = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field.Trim()] = new[] { errorMessage }.ToArray()
        };

        Errors = copy.AsReadOnly();
    }

    /// <summary>
    /// قاموس الأخطاء للقراءة فقط، يربط اسم كل حقل بمصفوفة رسائل الخطأ الخاصة به.
    /// </summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }
}

/// <summary>
/// استثناء يُرمى عند عدم العثور على مورد مطلوب في مسارات الاستعلام أو التعديل أو الحذف.
/// يبقى معزولاً عن طبقة الويب وتُحوّله طبقة العرض لاحقاً إلى استجابة عدم وجود مناسبة.
/// </summary>
public sealed class NotFoundException : Exception
{
    /// <summary>
    /// ينشئ استثناء عدم الوجود برسالة توضيحية مخصصة.
    /// </summary>
    /// <param name="message">رسالة تشرح المورد المفقود.</param>
    public NotFoundException(string message)
        : base(message)
    {
    }

    /// <summary>
    /// ينشئ استثناء عدم الوجود اعتماداً على اسم المورد ومعرّفه.
    /// </summary>
    /// <param name="resourceName">اسم المورد (مثل Product).</param>
    /// <param name="key">قيمة المعرّف الذي لم يُعثر عليه.</param>
    public NotFoundException(string resourceName, object key)
        : base($"لم يتم العثور على {resourceName} بالمعرّف '{key}'.")
    {
    }
}

/// <summary>
/// استثناء يُرمى عند حدوث تعارض مع قواعد العمل أو حالة البيانات الحالية
/// (مثل تكرار كود منتج فريد أو محاولة حذف منتج يمتلك حركات مسجّلة).
/// يبقى معزولاً عن طبقة الويب وتُحوّله طبقة العرض لاحقاً إلى استجابة تعارض مناسبة.
/// </summary>
public sealed class ConflictException : Exception
{
    /// <summary>
    /// ينشئ استثناء التعارض برسالة توضيحية واضحة.
    /// </summary>
    /// <param name="message">رسالة تشرح سبب التعارض.</param>
    public ConflictException(string message)
        : base(message)
    {
    }
}
