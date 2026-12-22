import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { apiErrorInterceptor } from './core/http/api-error.interceptor';
import { routes } from './app.routes';

/**
 * إعدادات تشغيل التطبيق الجذري (Standalone Bootstrap):
 * - تفعيل مراقبة الأخطاء العالمية للمتصفح (الافتراضي في Angular 22).
 * - تفعيل التوجيه بالمسارات المحمّلة كسولاً (Lazy-loaded routes).
 * - تفعيل HttpClient مع وسيط الأخطاء المركزي apiErrorInterceptor لتحويل كل خطأ إلى ApiError موحّد.
 */
export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(withInterceptors([apiErrorInterceptor]))
  ]
};
