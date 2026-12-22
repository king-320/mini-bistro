/**
 * أدوات الأعداد العشرية الدقيقة: تحويل آمن إلى نص عشري كامل، عدّ المنازل، وتنسيق العرض.
 * سبب وجودها: حقل type="number" يمرّر القيمة كـ number في JavaScript، وقد تُطبع بصيغة علمية (1e-7)
 * أو بخطأ فاصلة عائمة (0.30000000000000004)، فنعتمد التمثيل النصي العشري للتحقق من عدد المنازل.
 */

const DECIMAL_PATTERN = /^([+-]?)(\d*)\.?(\d*)(?:[eE]([+-]?\d+))?$/;
const MAX_EXPONENT = 400;

/**
 * يحوّل رقماً أو نصاً (بما فيه الصيغة العلمية e/E) إلى نص عشري عادي بدون أصفار لاحقة،
 * مثل 2.5000 ← "2.5" و 1e-7 ← "0.0000001". يعيد null للقيم الفارغة أو غير الرقمية أو غير المنتهية.
 * ويُسقط إشارة الصفر السالب (-0) فيعيد "0".
 */
export function toPlainDecimalString(value: unknown): string | null {
  let text: string;

  if (typeof value === 'number') {
    if (!Number.isFinite(value)) {
      return null;
    }
    text = String(value);
  } else if (typeof value === 'string') {
    text = value.trim();
    if (text === '') {
      return null;
    }
  } else {
    return null;
  }

  const match = DECIMAL_PATTERN.exec(text);
  if (!match) {
    return null;
  }

  const sign = match[1] === '-' ? '-' : '';
  const intPart = match[2] ?? '';
  const fracPart = match[3] ?? '';
  const exponent = match[4] ? Number(match[4]) : 0;

  if (intPart.length + fracPart.length === 0 || !Number.isFinite(exponent) || Math.abs(exponent) > MAX_EXPONENT) {
    return null;
  }

  const digits = intPart + fracPart;
  const pointIndex = intPart.length + exponent;

  let integerDigits: string;
  let fractionDigits: string;

  if (pointIndex <= 0) {
    integerDigits = '0';
    fractionDigits = '0'.repeat(-pointIndex) + digits;
  } else if (pointIndex >= digits.length) {
    integerDigits = digits + '0'.repeat(pointIndex - digits.length);
    fractionDigits = '';
  } else {
    integerDigits = digits.slice(0, pointIndex);
    fractionDigits = digits.slice(pointIndex);
  }

  integerDigits = integerDigits.replace(/^0+(?=\d)/, '');
  fractionDigits = fractionDigits.replace(/0+$/, '');

  const isZero = /^0*$/.test(integerDigits) && fractionDigits === '';
  if (isZero) {
    return '0';
  }

  const body = fractionDigits ? `${integerDigits}.${fractionDigits}` : integerDigits;
  return sign + body;
}

/**
 * يعدّ المنازل العشرية الفعلية للقيمة (بعد حذف الأصفار اللاحقة). يعيد 0 للقيم غير الصالحة.
 */
export function countDecimalPlaces(value: unknown): number {
  const plain = toPlainDecimalString(value);
  if (plain === null) {
    return 0;
  }

  const dotIndex = plain.indexOf('.');
  return dotIndex === -1 ? 0 : plain.length - dotIndex - 1;
}

/**
 * يقرّب فرق الكميات للعرض فقط إلى 3 منازل (Math.round(diff * 1000) / 1000)
 * ويحوّل -0 إلى 0 حتى لا يظهر فرق مثل 0.30000000000000004 أو -0.
 */
export function roundQuantityForDisplay(value: number): number {
  const rounded = Math.round(value * 1000) / 1000;
  return rounded === 0 ? 0 : rounded;
}

const QUANTITY_FORMAT = new Intl.NumberFormat('en-US', {
  minimumFractionDigits: 0,
  maximumFractionDigits: 3
});

const COST_FORMAT = new Intl.NumberFormat('en-US', {
  minimumFractionDigits: 0,
  maximumFractionDigits: 4
});

function formatWith(format: Intl.NumberFormat, value: number | null | undefined): string {
  if (value === null || value === undefined || !Number.isFinite(value)) {
    return '';
  }

  const text = format.format(value);
  return text === '-0' ? '0' : text;
}

/** يعرض كمية بأرقام لاتينية حتى 3 منازل بدون أصفار لاحقة (و -0 تصبح 0). */
export function formatQuantity(value: number | null | undefined): string {
  return formatWith(QUANTITY_FORMAT, value);
}

/** يعرض تكلفة وحدة أو متوسطاً بأرقام لاتينية حتى 4 منازل بدون أصفار لاحقة (و -0 تصبح 0). */
export function formatCost(value: number | null | undefined): string {
  return formatWith(COST_FORMAT, value);
}

/** يعرض فرق جرد موقّعاً: +1.5 للفائض، -2 للعجز، و 0 عند عدم وجود فرق. */
export function formatSignedQuantity(value: number): string {
  const rounded = roundQuantityForDisplay(value);
  const text = formatQuantity(rounded);
  return rounded > 0 ? `+${text}` : text;
}

const CURRENCY_FORMAT = new Intl.NumberFormat('en-US', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2
});

/** يعرض قيمة مالية بأرقام لاتينية ومنزلتين عشريتين ثابتتين (و -0 تصبح 0.00). */
export function formatCurrency(value: number | null | undefined): string {
  if (value === null || value === undefined || !Number.isFinite(value)) {
    return '';
  }

  const normalized = value === 0 ? 0 : value;
  const text = CURRENCY_FORMAT.format(normalized);
  return text === '-0.00' ? '0.00' : text;
}

const TIMEZONE_SUFFIX_PATTERN = /(?:[zZ]|[+-]\d{2}:?\d{2})$/;

/**
 * ينسّق تاريخ ووقت UTC القادم من الخادم باللغة الحالية مع أرقام لاتينية.
 * إذا وصل نص ISO بدون رمز منطقة زمنية في نهايته تُضاف "Z" قبل new Date(...)
 * حتى لا يُفسَّر خطأً بالتوقيت المحلي لجهاز المستخدم.
 */
export function formatDateTime(isoUtc: string | null | undefined, lang: 'ar' | 'en'): string {
  if (!isoUtc || !isoUtc.trim()) {
    return '—';
  }

  const trimmed = isoUtc.trim();
  const normalized = TIMEZONE_SUFFIX_PATTERN.test(trimmed) ? trimmed : `${trimmed}Z`;
  const parsed = new Date(normalized);
  if (Number.isNaN(parsed.getTime())) {
    return trimmed;
  }

  const locale = lang === 'ar' ? 'ar-EG-u-nu-latn' : 'en-GB';
  return new Intl.DateTimeFormat(locale, {
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false
  }).format(parsed);
}
