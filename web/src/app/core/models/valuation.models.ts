/**
 * سطر منتج واحد داخل تقرير تقييم المخزون (GET /api/reports/valuation).
 * القيمة (value) مقرّبة إلى منزلتين عشريتين على الخادم بأسلوب AwayFromZero.
 */
export interface ValuationItemDto {
  productId: number;
  code: string;
  name: string;
  unit: string;
  quantityOnHand: number;
  averageCost: number;
  value: number;
}

/**
 * نتيجة تقرير تقييم المخزون الكامل مع الإجمالي الكلي المحسوب كمجموع القيم المقرّبة.
 */
export interface ValuationReportDto {
  items: ValuationItemDto[];
  grandTotal: number;
}
