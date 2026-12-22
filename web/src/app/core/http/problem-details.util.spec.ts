import { HttpErrorResponse } from '@angular/common/http';
import { ApiError } from '../models/api.models';
import { TRANSLATIONS } from '../services/translations';
import { normalizeApiError } from './problem-details.util';

/**
 * اختبارات وحدة لدالة normalizeApiError المسؤولة عن تحويل أخطاء HTTP إلى ApiError موحّد.
 */
describe('problem-details.util', () => {
  it('يُعيد نفس الكائن دون إعادة تغليف إذا كان ApiError مسبقاً', () => {
    const existing: ApiError = {
      status: 409,
      title: 'Conflict',
      message: 'Already exists',
      errors: { code: ['Duplicate code'] },
      traceId: 'trace-123',
      isNetworkError: false
    };

    expect(normalizeApiError(existing, 'en')).toBe(existing);
  });

  it('يعالج انقطاع الاتصال (status === 0) بالعربية والإنجليزية', () => {
    const networkFailure = new HttpErrorResponse({ status: 0, statusText: 'Unknown Error' });

    const ar = normalizeApiError(networkFailure, 'ar');
    expect(ar.status).toBe(0);
    expect(ar.isNetworkError).toBe(true);
    expect(ar.title).toBe(TRANSLATIONS.ar.errNetworkTitle);
    expect(ar.message).toBe(TRANSLATIONS.ar.errNetworkMessage);
    expect(ar.errors).toEqual({});

    const en = normalizeApiError(networkFailure, 'en');
    expect(en.isNetworkError).toBe(true);
    expect(en.title).toBe(TRANSLATIONS.en.errNetworkTitle);
    expect(en.message).toBe(TRANSLATIONS.en.errNetworkMessage);
  });

  it('يستخرج detail و errors و traceId في 400 و 409 ويتجاهل الرسائل الفارغة أو المسافات', () => {
    const response = new HttpErrorResponse({
      status: 400,
      error: {
        title: 'Validation Failed',
        detail: 'Check the highlighted fields.',
        traceId: 'abc-trace-400',
        errors: {
          code: ['Code is required.', '   ', ''],
          unit: 'Unit is required.',
          emptyOnly: ['   ']
        }
      }
    });

    const normalized = normalizeApiError(response, 'en');
    expect(normalized.status).toBe(400);
    expect(normalized.title).toBe('Validation Failed');
    expect(normalized.message).toBe('Check the highlighted fields.');
    expect(normalized.traceId).toBe('abc-trace-400');
    expect(normalized.isNetworkError).toBe(false);
    expect(normalized.errors).toEqual({
      code: ['Code is required.'],
      unit: ['Unit is required.']
    });
  });

  it('يحلّل رد 409 القادم كنص JSON ويلتقط traceId', () => {
    const jsonText = JSON.stringify({
      title: 'Insufficient Stock',
      detail: 'Product has 3 available.',
      traceId: 'trace-409'
    });
    const response = new HttpErrorResponse({ status: 409, error: jsonText });

    const normalized = normalizeApiError(response, 'en');
    expect(normalized.status).toBe(409);
    expect(normalized.title).toBe('Insufficient Stock');
    expect(normalized.message).toBe('Product has 3 available.');
    expect(normalized.traceId).toBe('trace-409');
  });

  it('يتعامل بأمان مع النص العادي و HTML والرد الفارغ و JSON غير الصالح في أخطاء الخادم', () => {
    const plain = normalizeApiError(new HttpErrorResponse({ status: 500, error: 'Server exploded' }), 'en');
    expect(plain.status).toBe(500);
    expect(plain.title).toBe(TRANSLATIONS.en.errRequestTitle);
    expect(plain.message).toBe('Server exploded');

    const html = normalizeApiError(new HttpErrorResponse({ status: 500, error: '<html>Error</html>' }), 'en');
    expect(html.message).toBe(TRANSLATIONS.en.errUnexpectedMessage);

    const brokenJson = normalizeApiError(new HttpErrorResponse({ status: 500, error: '{bad json' }), 'en');
    expect(brokenJson.message).toBe(TRANSLATIONS.en.errUnexpectedMessage);

    const empty = normalizeApiError(new HttpErrorResponse({ status: 500, error: null }), 'ar');
    expect(empty.title).toBe(TRANSLATIONS.ar.errRequestTitle);
    expect(empty.message).toBe(TRANSLATIONS.ar.errUnexpectedMessage);
  });

  it('يعالج الاستثناءات غير المرتبطة بـ HttpErrorResponse بأمان', () => {
    const fromError = normalizeApiError(new Error('Boom'), 'en');
    expect(fromError.status).toBe(-1);
    expect(fromError.message).toBe('Boom');
    expect(fromError.isNetworkError).toBe(false);

    const fromUnknown = normalizeApiError(null, 'ar');
    expect(fromUnknown.status).toBe(-1);
    expect(fromUnknown.message).toBe(TRANSLATIONS.ar.errUnexpectedMessage);
  });
});
