import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { I18nService } from '../services/i18n.service';
import { normalizeApiError } from './problem-details.util';

/**
 * وسيط HTTP وظيفي مركزي (Single HTTP Error Interceptor) يلتقط كل أخطاء الـ API
 * ويحوّلها عبر normalizeApiError إلى كائن ApiError موحّد قبل وصولها إلى الخدمات أو الشاشات.
 */
export const apiErrorInterceptor: HttpInterceptorFn = (req, next) => {
  const i18n = inject(I18nService);

  return next(req).pipe(
    catchError((error: unknown) => throwError(() => normalizeApiError(error, i18n.lang())))
  );
};
