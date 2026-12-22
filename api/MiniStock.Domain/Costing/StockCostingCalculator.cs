namespace MiniStock.Domain.Costing;

/// <summary>
/// الحاسبة الصافية لقواعد متوسط التكلفة المرجّح وتقييم المخزون وفق Mini_Stock_Build_Task.pdf.
/// تعتمد على نوع <c>decimal</c> حصراً وتُبقي منطق الحسابات معزولاً عن قاعدة البيانات وطبقة HTTP
/// ليسهل استدعاؤها مباشرةً من طبقة الخدمة ومن اختبارات الوحدة.
/// </summary>
public static class StockCostingCalculator
{
    /// <summary>
    /// يحسب الرصيد والمتوسط الجديدَين عند تنفيذ حركة استلام مشتريات (Receive) وفق القاعدتين 1 و 3.
    /// إذا كان الرصيد السابق صفراً يُتجاهل المتوسط القديم ويُعتمد سعر الشراء الجديد مباشرةً.
    /// </summary>
    /// <param name="oldQuantity">الكمية المتاحة قبل الاستلام (صفر أو أكبر).</param>
    /// <param name="oldAverageCost">متوسط التكلفة الحالي قبل الاستلام (صفر أو أكبر).</param>
    /// <param name="receivedQuantity">الكمية المستلمة (يجب أن تكون أكبر من الصفر).</param>
    /// <param name="receivedUnitCost">تكلفة وحدة الشراء المستلمة (يجب أن تكون أكبر من الصفر).</param>
    /// <returns>نتيجة تحتوي على الكمية والمتوسط الجديدَين وبيانات حركة الاستلام الموجبة.</returns>
    public static StockBalanceResult CalculateReceive(
        decimal oldQuantity,
        decimal oldAverageCost,
        decimal receivedQuantity,
        decimal receivedUnitCost)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(oldQuantity);
        ArgumentOutOfRangeException.ThrowIfNegative(oldAverageCost);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(receivedQuantity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(receivedUnitCost);

        var movementUnitCost = CostingRules.RoundAverageCost(receivedUnitCost);
        var newQuantity = oldQuantity + receivedQuantity;

        // حالة حدّية (القاعدتان 1 و 3): عندما يكون الرصيد السابق صفراً يُتجاهَل oldAverageCost تماماً.
        var newAverageCost = oldQuantity == 0m
            ? movementUnitCost
            : CostingRules.RoundAverageCost(
                (oldQuantity * oldAverageCost + receivedQuantity * receivedUnitCost) / newQuantity);

        return new StockBalanceResult(
            NewQuantityOnHand: newQuantity,
            NewAverageCost: newAverageCost,
            MovementQuantity: receivedQuantity,
            MovementUnitCost: movementUnitCost);
    }

    /// <summary>
    /// يحسب الرصيد الجديد عند تنفيذ حركة صرف للمطبخ (Issue) وفق القاعدتين 2 و 3.
    /// يخرج الصرف بالمتوسط الحالي دون تغييره حتى لو وصلت الكمية المتاحة إلى الصفر.
    /// </summary>
    /// <param name="oldQuantity">الكمية المتاحة قبل الصرف (صفر أو أكبر).</param>
    /// <param name="oldAverageCost">متوسط التكلفة الحالي (صفر أو أكبر).</param>
    /// <param name="issuedQuantity">الكمية المطلوب صرفها (يجب أن تكون أكبر من الصفر ولا تتجاوز المتاح).</param>
    /// <returns>نتيجة تحتوي على الرصيد الجديد ونفس المتوسط السابق وبيانات حركة الصرف السالبة.</returns>
    /// <exception cref="InsufficientStockException">تُرمى إذا تجاوزت الكمية المطلوبة الرصيد المتاح.</exception>
    public static StockBalanceResult CalculateIssue(
        decimal oldQuantity,
        decimal oldAverageCost,
        decimal issuedQuantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(oldQuantity);
        ArgumentOutOfRangeException.ThrowIfNegative(oldAverageCost);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(issuedQuantity);

        if (issuedQuantity > oldQuantity)
        {
            throw new InsufficientStockException(oldQuantity, issuedQuantity);
        }

        var newQuantity = oldQuantity - issuedQuantity;

        // القاعدتان 2 و 3: متوسط التكلفة لا يتغير عند الصرف، وحتى عندما يصل الرصيد إلى 0 يبقى محفوظاً حتى الاستلام التالي.
        return new StockBalanceResult(
            NewQuantityOnHand: newQuantity,
            NewAverageCost: oldAverageCost,
            MovementQuantity: -issuedQuantity,
            MovementUnitCost: oldAverageCost);
    }

    /// <summary>
    /// يحسب فرق التسوية والرصيد الجديد عند الجرد الفعلي (Adjust) وفق القاعدة 4.
    /// يضبط الكمية على <paramref name="countedQuantity"/> دون تغيير المتوسط، ويُرفض الفرق الصفري.
    /// </summary>
    /// <param name="systemQuantity">الكمية المسجّلة في النظام حالياً (صفر أو أكبر).</param>
    /// <param name="currentAverageCost">متوسط التكلفة الحالي الذي لا يتغير عند التسوية (صفر أو أكبر).</param>
    /// <param name="countedQuantity">الكمية المجردة فعلياً (صفر أو أكبر).</param>
    /// <returns>نتيجة تحتوي على الكمية الجديدة ونفس المتوسط السابق وفرق الجرد الموقّع.</returns>
    /// <exception cref="ZeroAdjustmentException">تُرمى إذا كان الفرق بين الكمية المجردة ورصيد النظام صفراً.</exception>
    public static StockBalanceResult CalculateAdjust(
        decimal systemQuantity,
        decimal currentAverageCost,
        decimal countedQuantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(systemQuantity);
        ArgumentOutOfRangeException.ThrowIfNegative(currentAverageCost);
        ArgumentOutOfRangeException.ThrowIfNegative(countedQuantity);

        var difference = countedQuantity - systemQuantity;
        if (difference == 0m)
        {
            throw new ZeroAdjustmentException(systemQuantity);
        }

        // تسوية الجرد لا تغيّر متوسط التكلفة، وتُسجّل نفس المتوسط الحالي كـ UnitCost في حركة التسوية (الافتراض الموثّق 4).
        return new StockBalanceResult(
            NewQuantityOnHand: countedQuantity,
            NewAverageCost: currentAverageCost,
            MovementQuantity: difference,
            MovementUnitCost: currentAverageCost);
    }

    /// <summary>
    /// يحسب قيمة مخزون منتج واحد وفق القاعدة 7: حاصل ضرب الكمية في المتوسط مقرّباً لمنزلتين عشريتين بـ AwayFromZero.
    /// </summary>
    /// <param name="quantityOnHand">الكمية المتاحة للمنتج (صفر أو أكبر).</param>
    /// <param name="averageCost">متوسط التكلفة الحالي للمنتج (صفر أو أكبر).</param>
    /// <returns>قيمة المنتج مقرّبة إلى منزلتين عشريتين.</returns>
    public static decimal CalculateProductValue(decimal quantityOnHand, decimal averageCost)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(quantityOnHand);
        ArgumentOutOfRangeException.ThrowIfNegative(averageCost);

        return CostingRules.RoundValuation(quantityOnHand * averageCost);
    }

    /// <summary>
    /// يبني نتيجة التقييم الكاملة لمنتج واحد باستخدام <see cref="CalculateProductValue"/>.
    /// </summary>
    /// <param name="quantityOnHand">الكمية المتاحة للمنتج (صفر أو أكبر).</param>
    /// <param name="averageCost">متوسط التكلفة الحالي للمنتج (صفر أو أكبر).</param>
    /// <returns>كائن <see cref="ProductValuationResult"/> يحمل الكمية والمتوسط والقيمة المقرّبة.</returns>
    public static ProductValuationResult CalculateProductValuation(decimal quantityOnHand, decimal averageCost)
    {
        var value = CalculateProductValue(quantityOnHand, averageCost);
        return new ProductValuationResult(quantityOnHand, averageCost, value);
    }

    /// <summary>
    /// يحسب الإجمالي الكلي لتقييم المخزون وفق القاعدة 7 عبر تقريب كل قيمة إلى منزلتين قبل الجمع،
    /// ضماناً لتطابق الإجمالي حتى لو مرّر المستدعي قيماً لم تُقرَّب مسبقاً.
    /// </summary>
    /// <param name="roundedProductValues">مجموعة قيم المنتجات المالية.</param>
    /// <returns>مجموع القيم المقرّبة (ويساوي <c>0m</c> عند تمرير مجموعة فارغة).</returns>
    public static decimal CalculateGrandTotal(IEnumerable<decimal> roundedProductValues)
    {
        ArgumentNullException.ThrowIfNull(roundedProductValues);

        var total = 0m;
        foreach (var value in roundedProductValues)
        {
            total += CostingRules.RoundValuation(value);
        }

        return total;
    }

    /// <summary>
    /// يحسب الإجمالي الكلي لتقييم المخزون انطلاقاً من قائمة نتائج <see cref="ProductValuationResult"/>.
    /// </summary>
    /// <param name="valuations">مجموعة نتائج تقييم المنتجات.</param>
    /// <returns>مجموع القيم المقرّبة للمنتجات (ويساوي <c>0m</c> عند تمرير مجموعة فارغة).</returns>
    public static decimal CalculateGrandTotal(IEnumerable<ProductValuationResult> valuations)
    {
        ArgumentNullException.ThrowIfNull(valuations);
        return CalculateGrandTotal(valuations.Select(v => v.Value));
    }
}
