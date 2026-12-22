import {
  countDecimalPlaces,
  formatCost,
  formatCurrency,
  formatDateTime,
  formatQuantity,
  formatSignedQuantity,
  roundQuantityForDisplay,
  toPlainDecimalString
} from './decimal.util';

/**
 * اختبارات وحدة لأدوات الأعداد العشرية الدقيقة وتنسيق الأرقام والتواريخ (UTC).
 */
describe('decimal.util', () => {
  describe('toPlainDecimalString', () => {
    it('يُحوّل الصيغة العلمية إلى تمثيل عشري عادي كامل', () => {
      expect(toPlainDecimalString(1e-5)).toBe('0.00001');
      expect(toPlainDecimalString('1E-4')).toBe('0.0001');
      expect(toPlainDecimalString('2.5e3')).toBe('2500');
    });

    it('يزيل الأصفار اللاحقة والأصفار البادئة الزائدة', () => {
      expect(toPlainDecimalString('2.5000')).toBe('2.5');
      expect(toPlainDecimalString('00012.3400')).toBe('12.34');
      expect(toPlainDecimalString('0.0000')).toBe('0');
    });

    it('يُسقط إشارة الصفر السالب ويعيد 0', () => {
      expect(toPlainDecimalString(-0)).toBe('0');
      expect(toPlainDecimalString('-0.000')).toBe('0');
    });

    it('يحافظ على الإشارة السالبة للقيم غير الصفرية', () => {
      expect(toPlainDecimalString('-3.250')).toBe('-3.25');
    });

    it('يعيد null للقيم الفارغة أو غير الرقمية أو غير المنتهية', () => {
      expect(toPlainDecimalString('')).toBeNull();
      expect(toPlainDecimalString('   ')).toBeNull();
      expect(toPlainDecimalString(null)).toBeNull();
      expect(toPlainDecimalString(undefined)).toBeNull();
      expect(toPlainDecimalString('abc')).toBeNull();
      expect(toPlainDecimalString(Number.NaN)).toBeNull();
      expect(toPlainDecimalString(Number.POSITIVE_INFINITY)).toBeNull();
      expect(toPlainDecimalString(Number.NEGATIVE_INFINITY)).toBeNull();
    });
  });

  describe('countDecimalPlaces', () => {
    it('يعدّ المنازل الفعلية فقط بعد حذف الأصفار اللاحقة', () => {
      expect(countDecimalPlaces('2.5000')).toBe(1);
      expect(countDecimalPlaces('10.000')).toBe(0);
      expect(countDecimalPlaces('0.1234')).toBe(4);
      expect(countDecimalPlaces(1e-5)).toBe(5);
      expect(countDecimalPlaces('1E-4')).toBe(4);
    });

    it('يعيد 0 للقيم غير الصالحة', () => {
      expect(countDecimalPlaces('abc')).toBe(0);
      expect(countDecimalPlaces(null)).toBe(0);
    });
  });

  describe('roundQuantityForDisplay', () => {
    it('يعالج خطأ الفاصلة العائمة مثل 1.3 - 1.0 ويزيل -0', () => {
      expect(roundQuantityForDisplay(1.3 - 1.0)).toBe(0.3);
      expect(Object.is(roundQuantityForDisplay(-0), 0)).toBe(true);
      expect(Object.is(roundQuantityForDisplay(-0.0001), 0)).toBe(true);
      // دالة Math.round في JavaScript تقرّب نصف القيمة السالبة نحو +Infinity (-1.2345 ← -1.234) للعرض فقط.
      expect(roundQuantityForDisplay(-1.2345)).toBe(-1.234);
      expect(roundQuantityForDisplay(-1.2346)).toBe(-1.235);
    });
  });

  describe('formatQuantity و formatCost و formatCurrency و formatSignedQuantity', () => {
    it('ينسّق الكميات حتى 3 منازل والتكاليف حتى 4 منازل بأرقام لاتينية', () => {
      expect(formatQuantity(12.5)).toBe('12.5');
      expect(formatQuantity(12.3456)).toBe('12.346');
      expect(formatQuantity(-0)).toBe('0');
      expect(formatQuantity(null)).toBe('');

      expect(formatCost(6.25)).toBe('6.25');
      expect(formatCost(3.12345)).toBe('3.1235');
      expect(formatCost(-0)).toBe('0');
      expect(formatCost(undefined)).toBe('');
    });

    it('ينسّق القيمة المالية بمنزلتين ثابتتين ويحوّل -0 إلى 0.00', () => {
      expect(formatCurrency(5315)).toBe('5,315.00');
      expect(formatCurrency(-0)).toBe('0.00');
      expect(formatCurrency(-0.001)).toBe('0.00');
      expect(formatCurrency(Number.NaN)).toBe('');
    });

    it('يُظهر الإشارة الموجبة للفائض والسالبة للعجز وصفر عند التطابق', () => {
      expect(formatSignedQuantity(1.5)).toBe('+1.5');
      expect(formatSignedQuantity(-2)).toBe('-2');
      expect(formatSignedQuantity(0)).toBe('0');
      expect(formatSignedQuantity(-0)).toBe('0');
    });
  });

  describe('formatDateTime', () => {
    it('يعامل نص ISO بدون Z كتوقيت UTC مطابقاً تماماً للنص المنتهي بـ Z', () => {
      expect(formatDateTime('2026-01-15T10:00:00', 'en')).toBe(
        formatDateTime('2026-01-15T10:00:00Z', 'en')
      );
      expect(formatDateTime('2026-01-15T10:00:00', 'ar')).toBe(
        formatDateTime('2026-01-15T10:00:00Z', 'ar')
      );
    });

    it('يعيد شرطة للقيم الفارغة والنص الأصلي للتواريخ غير القابلة للتحليل', () => {
      expect(formatDateTime(null, 'ar')).toBe('—');
      expect(formatDateTime('   ', 'en')).toBe('—');
      expect(formatDateTime('not-a-date', 'en')).toBe('not-a-date');
    });
  });
});
