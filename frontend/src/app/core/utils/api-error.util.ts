import { HttpErrorResponse } from '@angular/common/http';
import { AppLang, TRANSLATIONS } from '../i18n/translations';

interface ProblemDetailsResponse {
  title?: string;
  detail?: string;
  status?: number;
  traceId?: string;
  errors?: Record<string, string[]>;
}

// استخراج رسالة الخطأ من ProblemDetails مع مراعاة لغة الواجهة لأخطاء الاتصال والبدائل
export function extractApiErrorMessage(
  error: unknown,
  fallback?: string,
  lang: AppLang = 'en'
): string {
  const defaultFallback = fallback ?? TRANSLATIONS[lang]['error.unexpected'];

  if (!(error instanceof HttpErrorResponse)) {
    return defaultFallback;
  }

  if (error.status === 0) {
    return TRANSLATIONS[lang]['error.network'];
  }

  const body = error.error as ProblemDetailsResponse | string | null | undefined;

  if (typeof body === 'string' && body.trim().length > 0) {
    return body.trim();
  }

  if (body && typeof body === 'object') {
    if (body.detail && body.detail.trim().length > 0) {
      return body.detail;
    }

    if (body.errors && typeof body.errors === 'object') {
      const firstError = Object.values(body.errors).flat().find((msg) => Boolean(msg));
      if (firstError) {
        return firstError;
      }
    }

    if (body.title && body.title.trim().length > 0) {
      return body.title;
    }
  }

  return error.message || defaultFallback;
}