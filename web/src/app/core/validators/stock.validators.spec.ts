import { FormControl } from '@angular/forms';
import {
  decimalPlacesValidator,
  nonBlankMaxLengthValidator,
  nonNegativeNumberValidator,
  optionalTrimmedMaxLengthValidator,
  positiveNumberValidator
} from './stock.validators';

/**
 * اختبارات وحدة لمدققات Reactive Forms المشتركة عبر شاشات المنتجات والاستلام والصرف والجرد.
 */
describe('stock.validators', () => {
  describe('nonBlankMaxLengthValidator', () => {
    const validator = nonBlankMaxLengthValidator(5);

    it('يترك القيمة الفارغة لـ Validators.required', () => {
      expect(validator(new FormControl(''))).toBeNull();
      expect(validator(new FormControl(null))).toBeNull();
    });

    it('يرفض النصوص المكوّنة من مسافات فقط بخطأ blank', () => {
      expect(validator(new FormControl('   '))).toEqual({ blank: true });
    });

    it('يفحص الطول بعد trim() فيقبل النص ضمن الحد ويرفض ما يتجاوزه', () => {
      expect(validator(new FormControl('  abc  '))).toBeNull();
      expect(validator(new FormControl('abcdef'))).toEqual({
        maxlength: { requiredLength: 5, actualLength: 6 }
      });
    });
  });

  describe('optionalTrimmedMaxLengthValidator', () => {
    const validator = optionalTrimmedMaxLengthValidator(5);

    it('يسمح بالقيمة الفارغة أو المسافات فقط', () => {
      expect(validator(new FormControl(null))).toBeNull();
      expect(validator(new FormControl(''))).toBeNull();
      expect(validator(new FormControl('   '))).toBeNull();
    });

    it('يتحقق من الطول الأقصى بعد trim()', () => {
      expect(validator(new FormControl('  12345  '))).toBeNull();
      expect(validator(new FormControl('123456'))).toEqual({
        maxlength: { requiredLength: 5, actualLength: 6 }
      });
    });
  });

  describe('decimalPlacesValidator', () => {
    const max3 = decimalPlacesValidator(3);
    const max4 = decimalPlacesValidator(4);

    it('يترك القيم الفارغة لـ Validators.required', () => {
      expect(max3(new FormControl(null))).toBeNull();
      expect(max3(new FormControl(''))).toBeNull();
      expect(max4(new FormControl(undefined))).toBeNull();
    });

    it('يقبل 2.5000 لأن عدد المنازل الفعلية بعد حذف الأصفار اللاحقة هو 1', () => {
      expect(max3(new FormControl('2.5000'))).toBeNull();
      expect(max4(new FormControl('2.5000'))).toBeNull();
    });

    it('يفرض حد 3 منازل للكميات وحد 4 منازل لتكلفة الوحدة', () => {
      expect(max3(new FormControl('0.123'))).toBeNull();
      expect(max3(new FormControl('0.1234'))).toEqual({ decimalPlaces: { max: 3, actual: 4 } });
      expect(max4(new FormControl('0.1234'))).toBeNull();
      expect(max4(new FormControl('0.12345'))).toEqual({ decimalPlaces: { max: 4, actual: 5 } });
    });

    it('يكشف المنازل الزائدة عند التمثيل العلمي 1e-5', () => {
      expect(max3(new FormControl(1e-5))).toEqual({ decimalPlaces: { max: 3, actual: 5 } });
      expect(max4(new FormControl(1e-5))).toEqual({ decimalPlaces: { max: 4, actual: 5 } });
    });

    it('يعيد خطأ number للقيم غير الرقمية', () => {
      expect(max3(new FormControl('abc'))).toEqual({ number: true });
    });
  });

  describe('nonNegativeNumberValidator', () => {
    const validator = nonNegativeNumberValidator();

    it('يقبل الصفر والموجب والفارغ ويرفض السالب وغير الرقمي', () => {
      expect(validator(new FormControl(null))).toBeNull();
      expect(validator(new FormControl(''))).toBeNull();
      expect(validator(new FormControl(0))).toBeNull();
      expect(validator(new FormControl('12.5'))).toBeNull();
      expect(validator(new FormControl('-0.001'))).toEqual({ negative: true });
      expect(validator(new FormControl('abc'))).toEqual({ number: true });
    });
  });

  describe('positiveNumberValidator', () => {
    const validator = positiveNumberValidator();

    it('يقبل القيم الموجبة والفارغة ويرفض الصفر والسالب وغير الرقمي', () => {
      expect(validator(new FormControl(null))).toBeNull();
      expect(validator(new FormControl(''))).toBeNull();
      expect(validator(new FormControl('0.001'))).toBeNull();
      expect(validator(new FormControl(0))).toEqual({ notPositive: true });
      expect(validator(new FormControl('-5'))).toEqual({ notPositive: true });
      expect(validator(new FormControl('xyz'))).toEqual({ number: true });
    });
  });
});
