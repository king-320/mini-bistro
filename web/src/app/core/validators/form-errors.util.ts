import { signal } from '@angular/core';
import { AbstractControl } from '@angular/forms';
import { ApiError } from '../models/api.models';
import { I18nService } from '../services/i18n.service';

/**
 * يقرأ رسائل خطأ الخادم لحقل معيّن من ApiError.errors بشكل غير حساس لحالة الأحرف،
 * ويدعم المفاتيح المتداخلة مثل lines[0].quantity بمطابقة آخر مقطع بعد النقطة.
 */
export function getServerFieldErrors(error: ApiError | null | undefined, field: string): string[] {
  if (!error) {
    return [];
  }

  const target = field.toLowerCase();
  const messages: string[] = [];

  for (const [key, values] of Object.entries(error.errors)) {
    const normalizedKey = key.toLowerCase();
    const lastSegment = normalizedKey.split('.').pop() ?? normalizedKey;
    if (normalizedKey === target || lastSegment === target) {
      messages.push(...values);
    }
  }

  return messages;
}

/**
 * يقرأ رسائل خطأ الخادم بمطابقة تامة للمفتاح (غير حساس لحالة الأحرف) دون مطابقة المقطع الأخير،
 * لمنع اختلاط أخطاء السطور (مثل lines[0].quantity) مع حقول النموذج العلوية.
 */
export function getExactServerFieldErrors(error: ApiError | null | undefined, field: string): string[] {
  if (!error) {
    return [];
  }

  const target = field.toLowerCase();
  const messages: string[] = [];

  for (const [key, values] of Object.entries(error.errors)) {
    if (key.toLowerCase() === target) {
      messages.push(...values);
    }
  }

  return messages;
}

const LINE_ERROR_KEY_PATTERN = /^lines\[(\d+)\]\.(.+)$/i;

/**
 * يحلّل مفاتيح أخطاء سطور FormArray القادمة من الخادم مثل "lines[1].quantity"
 * إلى { index, field } لربطها بمعرّف سطر ثابت (rowId).
 */
export function parseLineErrorKey(key: string): { index: number; field: string } | null {
  const match = LINE_ERROR_KEY_PATTERN.exec(key.trim());
  if (!match) {
    return null;
  }

  const index = Number(match[1]);
  const field = match[2].trim();
  if (!Number.isInteger(index) || index < 0 || field.length === 0) {
    return null;
  }

  return { index, field };
}

/**
 * حالة أخطاء الخادم داخل نافذة نموذج: تحتفظ بالخطأ العام (الشريط) وبرسائل كل حقل في Signals مستقلة
 * بدلاً من وضع خطأ "server" داخل control.errors (حتى لا يبقى form.invalid معلّقاً بخطأ قديم).
 */
export class ServerErrorState {
  private readonly fieldNames: readonly string[];
  private readonly fieldsSignal = signal<Record<string, string[]>>({});
  private readonly errorSignal = signal<ApiError | null>(null);

  /** الخطأ العام الأخير القادم من الخادم (يُعرض كشريط أعلى النموذج). */
  readonly error = this.errorSignal.asReadonly();

  constructor(fieldNames: readonly string[]) {
    this.fieldNames = fieldNames;
  }

  /** يحفظ الخطأ ويوزّع رسائله على الحقول المعروفة. */
  set(error: ApiError): void {
    const map: Record<string, string[]> = {};
    for (const field of this.fieldNames) {
      const messages = getServerFieldErrors(error, field);
      if (messages.length > 0) {
        map[field] = messages;
      }
    }

    this.fieldsSignal.set(map);
    this.errorSignal.set(error);
  }

  /** رسائل الخادم الحالية لحقل معيّن. */
  messagesFor(field: string): string[] {
    return this.fieldsSignal()[field] ?? [];
  }

  /** يمسح رسائل حقل واحد (يُستدعى تلقائياً عند تغيير المستخدم لقيمته). */
  clearField(field: string): void {
    const current = this.fieldsSignal();
    if (!(field in current)) {
      return;
    }

    const next = { ...current };
    delete next[field];
    this.fieldsSignal.set(next);
  }

  /** يمسح كل الأخطاء (يُستدعى قبل كل إرسال جديد). */
  clear(): void {
    this.fieldsSignal.set({});
    this.errorSignal.set(null);
  }
}

/** يترجم أخطاء التحقق المحلية للتحكم إلى رسالة مفهومة (تظهر بعد اللمس أو التعديل فقط). */
export function clientErrorMessage(control: AbstractControl, i18n: I18nService): string | null {
  if (!(control.touched || control.dirty) || !control.errors) {
    return null;
  }

  const errors = control.errors;
  if (errors['required'] || errors['blank']) {
    return i18n.t('valRequired');
  }

  if (errors['maxlength']) {
    return i18n.tf('valMaxLength', errors['maxlength'].requiredLength);
  }

  if (errors['decimalPlaces']) {
    return i18n.tf('valDecimalPlaces', errors['decimalPlaces'].max);
  }

  if (errors['negative']) {
    return i18n.t('valNonNegative');
  }

  if (errors['notPositive']) {
    return i18n.t('valPositive');
  }

  if (errors['number']) {
    return i18n.t('valNumber');
  }

  return null;
}

/** يدمج رسالة التحقق المحلية مع رسائل الخادم الخاصة بالحقل لعرضها تحته. */
export function fieldMessages(
  control: AbstractControl,
  serverMessages: string[],
  i18n: I18nService
): string[] {
  const local = clientErrorMessage(control, i18n);
  return local ? [local, ...serverMessages] : serverMessages;
}
