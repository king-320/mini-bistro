using System.Globalization;
using MiniStock.Application.Common.Exceptions;
using MiniStock.Application.Common.Models;
using MiniStock.Application.Common.Validation;
using MiniStock.Domain.Costing;
using Xunit;

namespace MiniStock.Tests.Common;

/// <summary>
/// اختبارات وحدة للأدوات المشتركة للتحقق والترقيم والاستثناءات الدفاعية
/// (<see cref="PaginationDefaults"/>، <see cref="StockValidationRules"/>، <see cref="CostingRules.HasValidDecimalPlaces"/>،
/// <see cref="ValidationErrorCollector"/>، و <see cref="AppValidationException"/>).
/// </summary>
public sealed class CommonValidationAndPaginationTests
{
    /// <summary>
    /// يتحقق من تطبيع معاملات الترقيم عند القيم الحدّية والأقل من 1 والأكبر من 100 والقيم الطبيعية.
    /// </summary>
    [Theory]
    [InlineData(1, 1, 1, 1)]
    [InlineData(0, 10, 1, 10)]
    [InlineData(-5, 0, 1, 10)]
    [InlineData(-5, -10, 1, 10)]
    [InlineData(1, 101, 1, 100)]
    [InlineData(3, 999, 3, 100)]
    [InlineData(2, 25, 2, 25)]
    [InlineData(1, 100, 1, 100)]
    public void PaginationDefaults_Normalize_AppliesBoundsAndDefaults(
        int inputPage,
        int inputPageSize,
        int expectedPage,
        int expectedPageSize)
    {
        // Arrange — القيم المُدخلة من Theory.

        // Act — تطبيع رقم الصفحة وحجمها.
        var (actualPage, actualPageSize) = PaginationDefaults.Normalize(inputPage, inputPageSize);

        // Assert — تطابق النتيجة مع الحدود المعتمدة (1..100).
        Assert.Equal(expectedPage, actualPage);
        Assert.Equal(expectedPageSize, actualPageSize);
    }

    /// <summary>
    /// يتحقق أن <see cref="StockValidationRules.NormalizeOptionalText"/> يزيل المسافات ويحوّل الفراغ إلى null.
    /// </summary>
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("  PO-123  ", "PO-123")]
    public void StockValidationRules_NormalizeOptionalText_TrimsOrReturnsNull(string? input, string? expected)
    {
        // Arrange — النص الاختياري المُدخل.

        // Act — تطبيع النص الاختياري.
        var actual = StockValidationRules.NormalizeOptionalText(input);

        // Assert — مطابقة الناتج المتوقع.
        Assert.Equal(expected, actual);
    }

    /// <summary>
    /// يتحقق من سلوك <see cref="StockValidationRules.HasMaxLength"/> ضمن الحد وعند الحد وعند التجاوز.
    /// </summary>
    [Theory]
    [InlineData("abc", 5, true)]
    [InlineData("abcde", 5, true)]
    [InlineData("abcdef", 5, false)]
    public void StockValidationRules_HasMaxLength_ChecksBoundaryAccurately(string value, int maxLength, bool expected)
    {
        // Arrange — النص والحد الأقصى.

        // Act — فحص الطول الأقصى.
        var actual = StockValidationRules.HasMaxLength(value, maxLength);

        // Assert — النتيجة تطابق الحد المسموح.
        Assert.Equal(expected, actual);
    }

    /// <summary>
    /// يتحقق من حراس <see cref="StockValidationRules.HasMaxLength"/> لـ null والحد الأقصى السالب.
    /// </summary>
    [Fact]
    public void StockValidationRules_HasMaxLength_WithInvalidArguments_Throws()
    {
        // Arrange / Act / Assert — رفض النص null والحد الأقصى السالب.
        Assert.Throws<ArgumentNullException>(() => StockValidationRules.HasMaxLength(null!, 10));
        Assert.Throws<ArgumentOutOfRangeException>(() => StockValidationRules.HasMaxLength("abc", -1));
    }

    /// <summary>
    /// يتحقق من دقة الكمية المسموحة (حتى 3 منازل عشرية) بما يشمل الأصفار اللاحقة الزائدة.
    /// </summary>
    [Theory]
    [InlineData("0", true)]
    [InlineData("5", true)]
    [InlineData("2.5", true)]
    [InlineData("0.125", true)]
    [InlineData("0.1234", false)]
    [InlineData("-0.0001", false)]
    public void StockValidationRules_IsValidQuantityPrecision_EnforcesThreeDecimals(string valueText, bool expected)
    {
        // Arrange — تحويل النص مباشرةً إلى decimal دقيق دون المرور بنوع double.
        var value = decimal.Parse(valueText, CultureInfo.InvariantCulture);

        // Act — التحقق من دقة الكمية.
        var actual = StockValidationRules.IsValidQuantityPrecision(value);

        // Assert — مطابقة النتيجة المتوقعة.
        Assert.Equal(expected, actual);
    }

    /// <summary>
    /// يتحقق أن الأصفار اللاحقة غير المؤثرة رياضياً في decimal مثل 2.5000m مقبولة ضمن دقة الكمية.
    /// </summary>
    [Fact]
    public void StockValidationRules_IsValidQuantityPrecision_AllowsTrailingZeros()
    {
        // Arrange — قيمة تحتوي 4 منازل في التمثيل الداخلي لكنها رياضياً منزلة واحدة فقط.
        const decimal valueWithTrailingZeros = 2.5000m;

        // Act — التحقق من دقة الكمية.
        var actual = StockValidationRules.IsValidQuantityPrecision(valueWithTrailingZeros);

        // Assert — مقبولة لأن القيمة الرياضية تساوي 2.5.
        Assert.True(actual);
    }

    /// <summary>
    /// يتحقق من دقة تكلفة الوحدة المسموحة (حتى 4 منازل عشرية) بما يشمل الأصفار اللاحقة الزائدة.
    /// </summary>
    [Theory]
    [InlineData("10", true)]
    [InlineData("10.1234", true)]
    [InlineData("10.12345", false)]
    public void StockValidationRules_IsValidUnitCostPrecision_EnforcesFourDecimals(string valueText, bool expected)
    {
        // Arrange — تحويل النص مباشرةً إلى decimal دقيق دون المرور بنوع double.
        var value = decimal.Parse(valueText, CultureInfo.InvariantCulture);

        // Act — التحقق من دقة التكلفة.
        var actual = StockValidationRules.IsValidUnitCostPrecision(value);

        // Assert — مطابقة النتيجة المتوقعة.
        Assert.Equal(expected, actual);
    }

    /// <summary>
    /// يتحقق أن الأصفار اللاحقة غير المؤثرة رياضياً مثل 10.50000m مقبولة ضمن دقة تكلفة الوحدة.
    /// </summary>
    [Fact]
    public void StockValidationRules_IsValidUnitCostPrecision_AllowsTrailingZeros()
    {
        // Arrange — قيمة تحتوي 5 منازل في التمثيل الداخلي لكنها رياضياً منزلة واحدة فقط.
        const decimal costWithTrailingZeros = 10.50000m;

        // Act — التحقق من دقة التكلفة.
        var actual = StockValidationRules.IsValidUnitCostPrecision(costWithTrailingZeros);

        // Assert — مقبولة.
        Assert.True(actual);
    }

    /// <summary>
    /// يتحقق من دالة <see cref="CostingRules.HasValidDecimalPlaces"/> للأعداد الصحيحة والأصفار اللاحقة والتجاوز والحد السالب.
    /// </summary>
    [Fact]
    public void CostingRules_HasValidDecimalPlaces_HandlesIntegersTrailingZerosOverflowAndNegativeLimit()
    {
        // Arrange — قيم اختبار متنوعة لدقة المنازل العشرية.
        const decimal integerValue = 42m;
        const decimal trailingZeros = 1.5000m;
        const decimal overflowValue = 1.55m;

        // Act — فحص الحالات الصالحة وغير الصالحة.
        var intValid = CostingRules.HasValidDecimalPlaces(integerValue, 0);
        var trailingValid = CostingRules.HasValidDecimalPlaces(trailingZeros, 1);
        var overflowValid = CostingRules.HasValidDecimalPlaces(overflowValue, 1);

        // Assert — التحقق من النتائج ورمي الاستثناء للحد السالب.
        Assert.True(intValid);
        Assert.True(trailingValid);
        Assert.False(overflowValid);
        Assert.Throws<ArgumentOutOfRangeException>(() => CostingRules.HasValidDecimalPlaces(1.5m, -1));
    }

    /// <summary>
    /// يتحقق أن <see cref="ValidationErrorCollector"/> الفارغ لا يبلغ عن أخطاء ولا يرمي استثناءً.
    /// </summary>
    [Fact]
    public void ValidationErrorCollector_WhenEmpty_HasNoErrorsAndDoesNotThrow()
    {
        // Arrange — مجمّع أخطاء جديد وفارغ.
        var collector = new ValidationErrorCollector();

        // Act — استدعاء ThrowIfAny دون أخطاء.
        var exception = Record.Exception(() => collector.ThrowIfAny());

        // Assert — لا توجد أخطاء ولا يُرمى أي استثناء.
        Assert.False(collector.HasErrors);
        Assert.Empty(collector.ToDictionary());
        Assert.Null(exception);
    }

    /// <summary>
    /// يتحقق من تجميع عدة رسائل لنفس الحقل بحالتَي أحرف مختلفتين دون الكتابة فوقها،
    /// ومن عزل اللقطة العائدة من <see cref="ValidationErrorCollector.ToDictionary"/> عن التعديل الخارجي.
    /// </summary>
    [Fact]
    public void ValidationErrorCollector_AccumulatesCaseInsensitivelyAndReturnsDefensiveSnapshots()
    {
        // Arrange — إضافة رسالتين لنفس الحقل بحالتَي أحرف مختلفتين.
        var collector = new ValidationErrorCollector();
        collector.Add("Code", "الكود مطلوب.");
        collector.Add("code", "طول الكود غير صالح.");

        // Act — أخذ لقطة ثم تعديل مصفوفتها خارجياً قبل أخذ لقطة ثانية ورمي الاستثناء.
        var snapshot = collector.ToDictionary();
        snapshot["code"][0] = "MUTATED";
        var secondSnapshot = collector.ToDictionary();
        var exception = Assert.Throws<AppValidationException>(() => collector.ThrowIfAny());

        // Assert — كلا الرسالتين محفوظتان ولم تتأثر اللقطة الثانية ولا الاستثناء بالتعديل الخارجي.
        Assert.True(collector.HasErrors);
        Assert.Single(secondSnapshot);
        Assert.Equal(new[] { "الكود مطلوب.", "طول الكود غير صالح." }, secondSnapshot["CODE"]);
        Assert.Equal(new[] { "الكود مطلوب.", "طول الكود غير صالح." }, exception.Errors["code"]);
    }

    /// <summary>
    /// يتحقق من الدمج غير الحساس لحالة الأحرف والنسخ الدفاعي الكامل للقاموس الأصلي والمصفوفة الداخلية
    /// في مُنشئ القاموس داخل <see cref="AppValidationException"/>، وكذلك الرسالة العربية الافتراضية.
    /// </summary>
    [Fact]
    public void AppValidationException_DictionaryConstructor_MergesKeysAndDefensivelyCopiesSource()
    {
        // Arrange — قاموس مصدر يحتوي مفتاحين يتطابقان دون حساسية لحالة الأحرف.
        var firstArray = new[] { "الكود مطلوب." };
        var secondArray = new[] { "صيغة الكود غير صالحة." };
        var source = new Dictionary<string, string[]>
        {
            ["Code"] = firstArray,
            ["code"] = secondArray
        };

        // Act — إنشاء الاستثناء ثم تعديل كلٍّ من القاموس الأصلي والمصفوفة الداخلية بعد الإنشاء.
        var exception = new AppValidationException(source, "   ");
        source["Extra"] = new[] { "خطأ خارجي مضاف." };
        firstArray[0] = "MUTATED";

        // Assert — عدم تأثر ex.Errors بأي من التعديلين، ودمج الرسالتين، وضبط الرسالة العربية الافتراضية.
        Assert.Equal("فشل التحقق من صحة البيانات المُدخلة.", exception.Message);
        Assert.Single(exception.Errors);
        Assert.False(exception.Errors.ContainsKey("Extra"));
        Assert.Equal(new[] { "الكود مطلوب.", "صيغة الكود غير صالحة." }, exception.Errors["CODE"]);
    }

    /// <summary>
    /// يتحقق من مُنشئ الحقل الواحد في <see cref="AppValidationException"/> وقص المسافات من اسم الحقل.
    /// </summary>
    [Fact]
    public void AppValidationException_SingleFieldConstructor_TrimsFieldAndStoresMessage()
    {
        // Arrange — اسم حقل بمسافات إضافية ورسالة تحقق.
        const string field = " name ";
        const string message = "اسم المنتج مطلوب.";

        // Act — إنشاء الاستثناء.
        var exception = new AppValidationException(field, message);

        // Assert — قص المسافات من المفتاح وتطابق الرسالة.
        Assert.Equal(message, exception.Message);
        Assert.Single(exception.Errors);
        Assert.True(exception.Errors.ContainsKey("name"));
        Assert.Equal(new[] { message }, exception.Errors["NAME"]);
    }
}
