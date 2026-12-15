import { CartItem, PricingPreview } from '../models/order.models';

// ثوابت قاعدة التسعير الرسمية لمطعم Mini Bistro (مطابقة تماماً لـ PricingCalculator.cs)
export const DISCOUNT_THRESHOLD = 500;
export const FOOD_DISCOUNT_RATE = 0.10;
export const MAX_DISCOUNT_CAP = 100;

// تقريب مالي لمنزلتين عشريتين لتجنب أخطاء الفاصلة العائمة في JavaScript
function roundMoney(value: number): number {
  return Math.round((value + Number.EPSILON) * 100) / 100;
}

// حساب معاينة المجموع والخصم والإجمالي لعناصر السلة الحالية
export function calculatePricingPreview(cartItems: CartItem[]): PricingPreview {
  if (cartItems.length === 0) {
    return {
      subtotal: 0,
      foodSubtotal: 0,
      discount: 0,
      total: 0,
      discountQualified: false,
      amountRemainingForDiscount: DISCOUNT_THRESHOLD,
    };
  }

  // الخطوة 1: المجموع الفرعي لجميع الأصناف (طعام + مشروبات)
  const subtotal = roundMoney(
    cartItems.reduce((sum, item) => sum + item.menuItem.price * item.quantity, 0)
  );

  // مجموع أصناف الطعام (Food) فقط لأن المشروبات لا تشملها نسبة الخصم
  const foodSubtotal = roundMoney(
    cartItems
      .filter((item) => item.menuItem.category === 'Food')
      .reduce((sum, item) => sum + item.menuItem.price * item.quantity, 0)
  );

  // الخطوة 2 و 3: تطبيق خصم 10% على الطعام فقط عند بلوغ 500 جنيه وبحد أقصى 100 جنيه
  const discountQualified = subtotal >= DISCOUNT_THRESHOLD;
  let discount = 0;

  if (discountQualified) {
    const rawFoodDiscount = roundMoney(foodSubtotal * FOOD_DISCOUNT_RATE);
    discount = Math.min(rawFoodDiscount, MAX_DISCOUNT_CAP);
  }

  // الخطوة 4: الإجمالي النهائي بعد الخصم
  const total = roundMoney(subtotal - discount);
  const amountRemainingForDiscount = discountQualified
    ? 0
    : roundMoney(DISCOUNT_THRESHOLD - subtotal);

  return {
    subtotal,
    foodSubtotal,
    discount,
    total,
    discountQualified,
    amountRemainingForDiscount,
  };
}