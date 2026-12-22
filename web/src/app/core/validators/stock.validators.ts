import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';
import { countDecimalPlaces, toPlainDecimalString } from '../utils/decimal.util';

/**
 * مدققات Reactive Forms المشتركة (تُستخدم في شاشة المنتجات الآن وفي شاشات الاستلام/الصرف في 5.3).
 * جميعها تترك القيم الفارغة (null / '') لـ Validators.required كي لا تتكرر رسائل الخطأ.
 */

/** يتحقق أن النص غير مكوّن من مسافات فقط ولا يتجاوز الحد بعد trim() (أخطاء: blank / maxlength). */
export function nonBlankMaxLengthValidator(maxLength: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value: unknown = control.value;
    if (typeof value !== 'string' || value.length === 0) {
      return null;
    }

    const trimmed = value.trim();
    if (trimmed.length === 0) {
      return { blank: true };
    }

    if (trimmed.length > maxLength) {
      return { maxlength: { requiredLength: maxLength, actualLength: trimmed.length } };
    }

    return null;
  };
}

/**
 * يتحقق أن عدد المنازل العشرية لا يتجاوز الحد (3 للكميات و 4 لتكلفة الوحدة)
 * اعتماداً على التمثيل النصي العشري الكامل فتُقبل القيمة 2.5000 وتُرفض 0.1234 مع حد 3 (أخطاء: number / decimalPlaces).
 */
export function decimalPlacesValidator(maxDecimals: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value: unknown = control.value;
    if (value === null || value === undefined || value === '') {
      return null;
    }

    if (toPlainDecimalString(value) === null) {
      return { number: true };
    }

    const actual = countDecimalPlaces(value);
    return actual > maxDecimals ? { decimalPlaces: { max: maxDecimals, actual } } : null;
  };
}

/** يتحقق أن الرقم غير سالب (للحقل reorderLevel و countedQuantity) (أخطاء: number / negative). */
export function nonNegativeNumberValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value: unknown = control.value;
    if (value === null || value === undefined || value === '') {
      return null;
    }

    const plain = toPlainDecimalString(value);
    if (plain === null) {
      return { number: true };
    }

    return Number(plain) < 0 ? { negative: true } : null;
  };
}

/**
 * يتحقق أن الرقم موجب تماماً (> 0) لحقول الكمية وتكلفة الوحدة في مستندات الاستلام والصرف
 * (أخطاء: number / notPositive).
 */
export function positiveNumberValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value: unknown = control.value;
    if (value === null || value === undefined || value === '') {
      return null;
    }

    const plain = toPlainDecimalString(value);
    if (plain === null) {
      return { number: true };
    }

    return Number(plain) <= 0 ? { notPositive: true } : null;
  };
}

/**
 * يتحقق أن النص الاختياري (مثل مرجع المستند reference) لا يتجاوز الحد الأقصى بعد trim()،
 * مع السماح بالقيمة الفارغة أو المكوّنة من مسافات فقط.
 */
export function optionalTrimmedMaxLengthValidator(maxLength: number): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value: unknown = control.value;
    if (typeof value !== 'string') {
      return null;
    }

    const trimmed = value.trim();
    if (trimmed.length === 0) {
      return null;
    }

    return trimmed.length > maxLength
      ? { maxlength: { requiredLength: maxLength, actualLength: trimmed.length } }
      : null;
  };
}
