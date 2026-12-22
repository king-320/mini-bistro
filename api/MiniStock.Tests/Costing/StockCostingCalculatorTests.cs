using System.Globalization;
using MiniStock.Domain.Costing;
using Xunit;

namespace MiniStock.Tests.Costing;

/// <summary>
/// اختبارات وحدة شاملة لحاسبة متوسط التكلفة المرجّح وتقييم المخزون (<see cref="StockCostingCalculator"/>).
/// تتحقق من الأمثلة المحلولة (1 إلى 6 و 9)، أسلوب التقريب <see cref="MidpointRounding.AwayFromZero"/>،
/// القاعدة 7 (تقريب كل منتج قبل الجمع)، والاستثناءات وحراس التحقق في طبقة النطاق.
/// </summary>
public sealed class StockCostingCalculatorTests
{
    /// <summary>
    /// المثال المحلول 1: أول استلام من رصيد صفري (10 @ 5) ينتج عنه كمية 10 ومتوسط 5 وحركة موجبة.
    /// </summary>
    [Fact]
    public void CalculateReceive_Example1_FromZeroBalance_SetsAverageToReceivedUnitCost()
    {
        // Arrange — رصيد ابتدائي صفري واستلام أول 10 وحدات بسعر 5.
        const decimal oldQty = 0m;
        const decimal oldAvg = 0m;
        const decimal receivedQty = 10m;
        const decimal receivedCost = 5m;

        // Act — تنفيذ حساب الاستلام.
        var result = StockCostingCalculator.CalculateReceive(oldQty, oldAvg, receivedQty, receivedCost);

        // Assert — الرصيد والمتوسط يصبحان 10 و 5 مع حركة موجبة بنفس التكلفة.
        Assert.Equal(10m, result.NewQuantityOnHand);
        Assert.Equal(5m, result.NewAverageCost);
        Assert.Equal(10m, result.MovementQuantity);
        Assert.Equal(5m, result.MovementUnitCost);
    }

    /// <summary>
    /// المثال المحلول 2: استلام ثانٍ على رصيد موجود (10 @ 5 ثم 10 @ 8) يحسب المتوسط المرجّح 6.5.
    /// </summary>
    [Fact]
    public void CalculateReceive_Example2_WeightedAverage_ReturnsExpectedAverage()
    {
        // Arrange — رصيد 10 بمتوسط 5 واستلام 10 إضافية بسعر 8.
        const decimal oldQty = 10m;
        const decimal oldAvg = 5m;
        const decimal receivedQty = 10m;
        const decimal receivedCost = 8m;

        // Act — حساب المتوسط المرجّح الجديد.
        var result = StockCostingCalculator.CalculateReceive(oldQty, oldAvg, receivedQty, receivedCost);

        // Assert — (10*5 + 10*8) / 20 = 6.5.
        Assert.Equal(20m, result.NewQuantityOnHand);
        Assert.Equal(6.5m, result.NewAverageCost);
        Assert.Equal(10m, result.MovementQuantity);
        Assert.Equal(8m, result.MovementUnitCost);
    }

    /// <summary>
    /// المثال المحلول 3: صرف 5 من 20 @ 6.5 يُبقي المتوسط ثابتاً ويسجل حركة سالبة وتكون القيمة 97.50.
    /// </summary>
    [Fact]
    public void CalculateIssue_Example3_KeepsAverageUnchangedAndMatchesValuation()
    {
        // Arrange — رصيد 20 بمتوسط 6.5 وصرف 5 وحدات.
        const decimal oldQty = 20m;
        const decimal oldAvg = 6.5m;
        const decimal issuedQty = 5m;

        // Act — تنفيذ الصرف ثم حساب قيمة المخزون المتبقي.
        var issueResult = StockCostingCalculator.CalculateIssue(oldQty, oldAvg, issuedQty);
        var remainingValue = StockCostingCalculator.CalculateProductValue(
            issueResult.NewQuantityOnHand,
            issueResult.NewAverageCost);

        // Assert — الكمية 15، المتوسط ثابت 6.5، الحركة -5 @ 6.5، والقيمة 97.50.
        Assert.Equal(15m, issueResult.NewQuantityOnHand);
        Assert.Equal(6.5m, issueResult.NewAverageCost);
        Assert.Equal(-5m, issueResult.MovementQuantity);
        Assert.Equal(6.5m, issueResult.MovementUnitCost);
        Assert.Equal(97.50m, remainingValue);
    }

    /// <summary>
    /// المثال المحلول 4: صرف كامل الكمية حتى الصفر (15 من 15 @ 6.5) يحفظ متوسط التكلفة دون تصفيره.
    /// </summary>
    [Fact]
    public void CalculateIssue_Example4_ToZeroBalance_PreservesAverageCost()
    {
        // Arrange — رصيد 15 بمتوسط 6.5 وطلب صرف كامل الرصيد.
        const decimal oldQty = 15m;
        const decimal oldAvg = 6.5m;
        const decimal issuedQty = 15m;

        // Act — تنفيذ صرف كامل الرصيد.
        var result = StockCostingCalculator.CalculateIssue(oldQty, oldAvg, issuedQty);

        // Assert — الرصيد صفر مع بقاء المتوسط محفوظاً عند 6.5.
        Assert.Equal(0m, result.NewQuantityOnHand);
        Assert.Equal(6.5m, result.NewAverageCost);
        Assert.Equal(-15m, result.MovementQuantity);
        Assert.Equal(6.5m, result.MovementUnitCost);
    }

    /// <summary>
    /// المثال المحلول 5: استلام جديد بعد رصيد صفري (4 @ 10) يتجاهل المتوسط القديم (6.5) تماماً.
    /// </summary>
    [Fact]
    public void CalculateReceive_Example5_AfterZeroBalance_IgnoresPreviousAverageCost()
    {
        // Arrange — رصيد صفري مع متوسط قديم محفوظ (6.5) واستلام 4 وحدات بسعر 10.
        const decimal oldQty = 0m;
        const decimal oldAvg = 6.5m;
        const decimal receivedQty = 4m;
        const decimal receivedCost = 10m;

        // Act — تنفيذ الاستلام الجديد.
        var result = StockCostingCalculator.CalculateReceive(oldQty, oldAvg, receivedQty, receivedCost);

        // Assert — المتوسط الجديد يساوي 10 مباشرةً مع تجاهل 6.5 القديم.
        Assert.Equal(4m, result.NewQuantityOnHand);
        Assert.Equal(10m, result.NewAverageCost);
        Assert.Equal(4m, result.MovementQuantity);
        Assert.Equal(10m, result.MovementUnitCost);
    }

    /// <summary>
    /// المثال المحلول 6: استلام (2 @ 10 ثم 1 @ 11) يقرّب المتوسط إلى 4 منازل عشرية (10.3333).
    /// </summary>
    [Fact]
    public void CalculateReceive_Example6_RoundsAverageToFourDecimalPlaces()
    {
        // Arrange — رصيد 2 بمتوسط 10 واستلام وحدة واحدة بسعر 11.
        const decimal oldQty = 2m;
        const decimal oldAvg = 10m;
        const decimal receivedQty = 1m;
        const decimal receivedCost = 11m;

        // Act — تنفيذ الاستلام وحساب المتوسط المقرّب.
        var result = StockCostingCalculator.CalculateReceive(oldQty, oldAvg, receivedQty, receivedCost);

        // Assert — (2*10 + 1*11) / 3 = 10.333333... -> 10.3333.
        Assert.Equal(3m, result.NewQuantityOnHand);
        Assert.Equal(10.3333m, result.NewAverageCost);
        Assert.Equal(1m, result.MovementQuantity);
        Assert.Equal(11m, result.MovementUnitCost);
    }

    /// <summary>
    /// يتحقق أن تقريب متوسط التكلفة يستخدم AwayFromZero عند منتصف المسافة تماماً وليس ToEven.
    /// </summary>
    [Fact]
    public void CalculateReceive_AndRoundAverageCost_AtExactMidpoint_RoundsAwayFromZero()
    {
        // Arrange — متوسط خام يساوي 10.00025m بالضبط (التقريب المصرفي ToEven كان سيعيد 10.0002m).
        const decimal oldQty = 1m;
        const decimal oldAvg = 10.0002m;
        const decimal receivedQty = 1m;
        const decimal receivedCost = 10.0003m;

        // Act — حساب المتوسط ودالة التقريب المباشرة عند منتصف المسافة.
        var receiveResult = StockCostingCalculator.CalculateReceive(oldQty, oldAvg, receivedQty, receivedCost);
        var roundedMidpoint = CostingRules.RoundAverageCost(10.00045m);

        // Assert — كلا القيمتين تُقرّبان بعيداً عن الصفر إلى الأعلى.
        Assert.Equal(2m, receiveResult.NewQuantityOnHand);
        Assert.Equal(10.0003m, receiveResult.NewAverageCost);
        Assert.Equal(10.0005m, roundedMidpoint);
    }

    /// <summary>
    /// المثال المحلول 9 وحالات التسوية: عجز (لأسفل)، فائض (لأعلى)، وتصفير الرصيد مع ثبات المتوسط.
    /// </summary>
    [Theory]
    [InlineData("10", "5", "8", "-2")]
    [InlineData("10", "5", "12.5", "2.5")]
    [InlineData("4", "10", "0", "-4")]
    public void CalculateAdjust_Example9_AndVariants_ComputesSignedDeltaAndKeepsAverage(
        string systemQtyText,
        string currentAvgText,
        string countedQtyText,
        string expectedDeltaText)
    {
        // Arrange — تحويل النصوص إلى decimal صافي دون أي مرور بنوع double.
        var systemQty = decimal.Parse(systemQtyText, CultureInfo.InvariantCulture);
        var currentAvg = decimal.Parse(currentAvgText, CultureInfo.InvariantCulture);
        var countedQty = decimal.Parse(countedQtyText, CultureInfo.InvariantCulture);
        var expectedDelta = decimal.Parse(expectedDeltaText, CultureInfo.InvariantCulture);

        // Act — تنفيذ تسوية الجرد الفعلي.
        var result = StockCostingCalculator.CalculateAdjust(systemQty, currentAvg, countedQty);

        // Assert — الكمية تصبح المجردة، المتوسط ثابت، والفرق موقّع بدقة مع حفظ المتوسط كتكلفة حركة.
        Assert.Equal(countedQty, result.NewQuantityOnHand);
        Assert.Equal(currentAvg, result.NewAverageCost);
        Assert.Equal(expectedDelta, result.MovementQuantity);
        Assert.Equal(currentAvg, result.MovementUnitCost);
    }

    /// <summary>
    /// يتحقق من رمي <see cref="InsufficientStockException"/> وحفظ الكميتين عند طلب صرف أكبر من المتاح.
    /// </summary>
    [Fact]
    public void CalculateIssue_WhenRequestedExceedsAvailable_ThrowsInsufficientStockException()
    {
        // Arrange — رصيد متاح 5 وطلب صرف 6 وحدات.
        const decimal availableQty = 5m;
        const decimal avgCost = 10m;
        const decimal requestedQty = 6m;

        // Act — محاولة الصرف المتجاوز للرصيد.
        var exception = Assert.Throws<InsufficientStockException>(
            () => StockCostingCalculator.CalculateIssue(availableQty, avgCost, requestedQty));

        // Assert — خصائص الاستثناء تحفظ الرصيد المتاح والكمية المطلوبة بدقة.
        Assert.Equal(availableQty, exception.AvailableQuantity);
        Assert.Equal(requestedQty, exception.RequestedQuantity);
    }

    /// <summary>
    /// يتحقق من رمي <see cref="ZeroAdjustmentException"/> وحفظ رصيد النظام عند تطابق الكمية المجردة معه.
    /// </summary>
    [Fact]
    public void CalculateAdjust_WhenCountedEqualsSystem_ThrowsZeroAdjustmentException()
    {
        // Arrange — رصيد النظام والكمية المجردة متطابقان (10).
        const decimal systemQty = 10m;
        const decimal currentAvg = 5m;

        // Act — محاولة تنفيذ تسوية بفرق صفري.
        var exception = Assert.Throws<ZeroAdjustmentException>(
            () => StockCostingCalculator.CalculateAdjust(systemQty, currentAvg, systemQty));

        // Assert — حفظ رصيد النظام المطابق داخل الاستثناء.
        Assert.Equal(systemQty, exception.SystemQuantity);
    }

    /// <summary>
    /// يتحقق من حراس <see cref="StockCostingCalculator.CalculateReceive"/> للقيم المرفوضة فعلياً فقط.
    /// </summary>
    [Theory]
    [InlineData("-1", "5", "1", "5")]
    [InlineData("1", "-0.01", "1", "5")]
    [InlineData("1", "5", "0", "5")]
    [InlineData("1", "5", "-1", "5")]
    [InlineData("1", "5", "1", "0")]
    [InlineData("1", "5", "1", "-5")]
    public void CalculateReceive_WithInvalidArguments_ThrowsArgumentOutOfRangeException(
        string oldQtyText,
        string oldAvgText,
        string receivedQtyText,
        string receivedCostText)
    {
        // Arrange — تحويل المدخلات النصية إلى decimal دقيق.
        var oldQty = decimal.Parse(oldQtyText, CultureInfo.InvariantCulture);
        var oldAvg = decimal.Parse(oldAvgText, CultureInfo.InvariantCulture);
        var receivedQty = decimal.Parse(receivedQtyText, CultureInfo.InvariantCulture);
        var receivedCost = decimal.Parse(receivedCostText, CultureInfo.InvariantCulture);

        // Act / Assert — oldQty و oldAvg يرفضان السالب فقط، والكمية والتكلفة المستلمة ترفضان <= 0.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => StockCostingCalculator.CalculateReceive(oldQty, oldAvg, receivedQty, receivedCost));
    }

    /// <summary>
    /// يتحقق من حراس <see cref="StockCostingCalculator.CalculateIssue"/> للقيم المرفوضة فعلياً فقط.
    /// </summary>
    [Theory]
    [InlineData(-1, 5, 1)]
    [InlineData(1, -5, 1)]
    [InlineData(5, 5, 0)]
    [InlineData(5, 5, -1)]
    public void CalculateIssue_WithInvalidArguments_ThrowsArgumentOutOfRangeException(
        decimal oldQty,
        decimal oldAvg,
        decimal issuedQty)
    {
        // Arrange / Act / Assert — oldQty و oldAvg يرفضان السالب، والكمية المصروفة ترفض <= 0.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => StockCostingCalculator.CalculateIssue(oldQty, oldAvg, issuedQty));
    }

    /// <summary>
    /// يتحقق من حراس <see cref="StockCostingCalculator.CalculateAdjust"/> للقيم السالبة المرفوضة.
    /// </summary>
    [Theory]
    [InlineData("-1", "5", "2")]
    [InlineData("5", "-1", "2")]
    [InlineData("5", "5", "-0.001")]
    public void CalculateAdjust_WithNegativeArguments_ThrowsArgumentOutOfRangeException(
        string systemQtyText,
        string currentAvgText,
        string countedQtyText)
    {
        // Arrange — تحويل المدخلات النصية إلى decimal دقيق.
        var systemQty = decimal.Parse(systemQtyText, CultureInfo.InvariantCulture);
        var currentAvg = decimal.Parse(currentAvgText, CultureInfo.InvariantCulture);
        var countedQty = decimal.Parse(countedQtyText, CultureInfo.InvariantCulture);

        // Act / Assert — جميع معاملات التسوية ترفض القيم السالبة.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => StockCostingCalculator.CalculateAdjust(systemQty, currentAvg, countedQty));
    }

    /// <summary>
    /// يتحقق من رفض القيم السالبة في <see cref="StockCostingCalculator.CalculateProductValue"/>
    /// و <see cref="StockCostingCalculator.CalculateProductValuation"/>.
    /// </summary>
    [Theory]
    [InlineData("-1", "10")]
    [InlineData("10", "-0.01")]
    public void CalculateProductValue_AndValuation_WithNegativeArguments_ThrowsArgumentOutOfRangeException(
        string quantityText,
        string averageCostText)
    {
        // Arrange — تحويل المدخلات النصية إلى decimal دقيق.
        var quantity = decimal.Parse(quantityText, CultureInfo.InvariantCulture);
        var averageCost = decimal.Parse(averageCostText, CultureInfo.InvariantCulture);

        // Act / Assert — كلا الدالتين ترفضان الكمية أو المتوسط السالب.
        Assert.Throws<ArgumentOutOfRangeException>(
            () => StockCostingCalculator.CalculateProductValue(quantity, averageCost));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => StockCostingCalculator.CalculateProductValuation(quantity, averageCost));
    }

    /// <summary>
    /// يتحقق من إرجاع جميع حقول <see cref="ProductValuationResult"/> بدقة عند رصيد صفري مع متوسط محفوظ.
    /// </summary>
    [Fact]
    public void CalculateProductValuation_WithZeroQuantityAndSavedAverage_ReturnsZeroValueAndPreservesFields()
    {
        // Arrange — منتج برصيد صفر ومتوسط محفوظ 6.5.
        const decimal quantity = 0m;
        const decimal averageCost = 6.5m;

        // Act — حساب نتيجة التقييم الكاملة.
        var valuation = StockCostingCalculator.CalculateProductValuation(quantity, averageCost);

        // Assert — مطابقة جميع الحقول الثلاثة.
        Assert.Equal(0m, valuation.QuantityOnHand);
        Assert.Equal(6.5m, valuation.AverageCost);
        Assert.Equal(0m, valuation.Value);
    }

    /// <summary>
    /// القاعدة 7: تقريب قيمة المنتج لمنزلتين عشريتين بأسلوب AwayFromZero عند منتصف المسافة تماماً.
    /// </summary>
    [Theory]
    [InlineData("1", "10.025", "10.03")]
    [InlineData("1", "10.005", "10.01")]
    public void CalculateProductValuation_AtExactMidpoint_RoundsAwayFromZero(
        string quantityText,
        string averageCostText,
        string expectedValueText)
    {
        // Arrange — نستخدم النصوص للتحويل المباشر إلى decimal دقيق دون أي تقريب وسيط من double.
        var quantity = decimal.Parse(quantityText, CultureInfo.InvariantCulture);
        var averageCost = decimal.Parse(averageCostText, CultureInfo.InvariantCulture);
        var expectedValue = decimal.Parse(expectedValueText, CultureInfo.InvariantCulture);

        // Act — حساب نتيجة التقييم.
        var valuation = StockCostingCalculator.CalculateProductValuation(quantity, averageCost);

        // Assert — التقريب بعيداً عن الصفر إلى 10.03 و 10.01.
        Assert.Equal(quantity, valuation.QuantityOnHand);
        Assert.Equal(averageCost, valuation.AverageCost);
        Assert.Equal(expectedValue, valuation.Value);
    }

    /// <summary>
    /// القاعدة 7: تقريب كل منتج لمنزلتين قبل الجمع (3 × 1.004 = 3.00 وليس 3.01) لكلتا صيغتَي CalculateGrandTotal.
    /// </summary>
    [Fact]
    public void CalculateGrandTotal_BothOverloads_RoundsEachProductBeforeSumming()
    {
        // Arrange — ثلاثة منتجات قيمة كل منها الخام 1.004 (مجموع الخام 3.012 يقرّب خطأً إلى 3.01).
        var rawValues = new[] { 1.004m, 1.004m, 1.004m };
        var valuations = new[]
        {
            StockCostingCalculator.CalculateProductValuation(1m, 1.004m),
            StockCostingCalculator.CalculateProductValuation(1m, 1.004m),
            StockCostingCalculator.CalculateProductValuation(1m, 1.004m)
        };

        // Act — حساب الإجمالي الكلي بكلتا الصيغتين.
        var totalFromRawValues = StockCostingCalculator.CalculateGrandTotal(rawValues);
        var totalFromValuations = StockCostingCalculator.CalculateGrandTotal(valuations);

        // Assert — كل منتج يُقرّب إلى 1.00 أولاً فيصبح الإجمالي 3.00 بالضبط.
        Assert.Equal(3.00m, totalFromRawValues);
        Assert.Equal(3.00m, totalFromValuations);
    }

    /// <summary>
    /// يتحقق أن القائمة الفارغة تعيد 0م في كلتا صيغتَي CalculateGrandTotal.
    /// </summary>
    [Fact]
    public void CalculateGrandTotal_EmptySequences_ReturnsZero()
    {
        // Arrange — مجموعات فارغة.
        var emptyDecimals = Array.Empty<decimal>();
        var emptyValuations = Array.Empty<ProductValuationResult>();

        // Act — حساب الإجمالي الكلي.
        var totalFromDecimals = StockCostingCalculator.CalculateGrandTotal(emptyDecimals);
        var totalFromValuations = StockCostingCalculator.CalculateGrandTotal(emptyValuations);

        // Assert — الإجمالي يساوي صفراً.
        Assert.Equal(0m, totalFromDecimals);
        Assert.Equal(0m, totalFromValuations);
    }

    /// <summary>
    /// يتحقق من رفض القيمة null في كلتا صيغتَي CalculateGrandTotal.
    /// </summary>
    [Fact]
    public void CalculateGrandTotal_NullSequence_ThrowsArgumentNullException()
    {
        // Arrange / Act / Assert — رمي ArgumentNullException عند تمرير مجموعة null.
        Assert.Throws<ArgumentNullException>(
            () => StockCostingCalculator.CalculateGrandTotal((IEnumerable<decimal>)null!));
        Assert.Throws<ArgumentNullException>(
            () => StockCostingCalculator.CalculateGrandTotal((IEnumerable<ProductValuationResult>)null!));
    }
}
