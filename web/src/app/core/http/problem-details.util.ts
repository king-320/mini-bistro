import { HttpErrorResponse } from '@angular/common/http';
import { ApiError, ProblemDetails, isApiError } from '../models/api.models';
import { SupportedLang, TRANSLATIONS } from '../services/translations';

/**
 * يحوّل أي خطأ صادر عن HttpClient إلى كائن ApiError موحّد وقابل للعرض في جميع الشاشات.
 * - يتجنّب إعادة التغليف إذا كان الخطأ بصيغة ApiError مسبقاً.
 * - يعالج حالة انقطاع الاتصال أو توقف الخادم (status === 0) برسالة واضحة حسب لغة الواجهة.
 * - يتعامل بأمان مع الردود غير JSON أو الفارغة دون رمي استثناءات ثانوية.
 */
export function normalizeApiError(error: unknown, lang: SupportedLang = 'ar'): ApiError {
  if (isApiError(error)) {
    return error;
  }

  const messages = TRANSLATIONS[lang];

  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return {
        status: 0,
        title: messages.errNetworkTitle,
        message: messages.errNetworkMessage,
        errors: {},
        isNetworkError: true
      };
    }

    const problem = extractProblemDetails(error.error);
    const errors = normalizeFieldErrors(problem?.errors);
    const fallbackTitle = messages.errRequestTitle;
    const title = readNonEmptyString(problem?.title) ?? fallbackTitle;
    const message =
      readNonEmptyString(problem?.detail) ??
      extractPlainTextError(error.error) ??
      readNonEmptyString(problem?.title) ??
      messages.errUnexpectedMessage;

    return {
      status: error.status,
      title,
      message,
      errors,
      traceId: readNonEmptyString(problem?.traceId),
      isNetworkError: false
    };
  }

  const fallbackMessage =
    error instanceof Error && error.message.trim().length > 0
      ? error.message
      : messages.errUnexpectedMessage;

  return {
    status: -1,
    title: messages.errUnexpectedTitle,
    message: fallbackMessage,
    errors: {},
    isNetworkError: false
  };
}

function extractProblemDetails(payload: unknown): ProblemDetails | null {
  if (!payload) {
    return null;
  }

  if (typeof payload === 'string') {
    const trimmed = payload.trim();
    if (!trimmed.startsWith('{')) {
      return null;
    }

    try {
      const parsed: unknown = JSON.parse(trimmed);
      return parsed && typeof parsed === 'object' ? (parsed as ProblemDetails) : null;
    } catch {
      return null;
    }
  }

  if (typeof payload === 'object') {
    return payload as ProblemDetails;
  }

  return null;
}

function normalizeFieldErrors(rawErrors: unknown): Record<string, string[]> {
  if (!rawErrors || typeof rawErrors !== 'object') {
    return {};
  }

  const normalized: Record<string, string[]> = {};
  for (const [key, value] of Object.entries(rawErrors)) {
    if (Array.isArray(value)) {
      const validMessages = value.filter((item): item is string => typeof item === 'string' && item.trim().length > 0);
      if (validMessages.length > 0) {
        normalized[key] = validMessages;
      }
    } else if (typeof value === 'string' && value.trim().length > 0) {
      normalized[key] = [value];
    }
  }

  return normalized;
}

function extractPlainTextError(payload: unknown): string | undefined {
  if (typeof payload !== 'string') {
    return undefined;
  }

  const trimmed = payload.trim();
  if (!trimmed || trimmed.startsWith('{') || trimmed.startsWith('<')) {
    return undefined;
  }

  return trimmed;
}

function readNonEmptyString(value: unknown): string | undefined {
  if (typeof value !== 'string') {
    return undefined;
  }

  const trimmed = value.trim();
  return trimmed.length > 0 ? trimmed : undefined;
}
