/**
 * نموذج نتيجة القوائم المرقّمة المطابق حرفياً لعقد الخادم:
 * { items, totalCount, page, pageSize } بدون حقول إضافية.
 */
export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

/**
 * نموذج استجابة الأخطاء القياسية (RFC 7807 / application/problem+json)
 * الصادرة من ExceptionHandlingMiddleware و InvalidModelStateResponseFactory.
 */
export interface ProblemDetails {
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

/**
 * كائن الخطأ الموحّد الذي يمرّره apiErrorInterceptor إلى جميع الخدمات والشاشات
 * لتفادي تكرار تحليل HttpErrorResponse داخل كل مكوّن.
 */
export interface ApiError {
  status: number;
  title: string;
  message: string;
  errors: Record<string, string[]>;
  traceId?: string;
  isNetworkError: boolean;
}

/**
 * حارس نوع (Type Guard) للتحقق مما إذا كان الخطأ قد تم تطبيعه مسبقاً إلى ApiError
 * لمنع إعادة التغليف المزدوج عند تمرير الخطأ عبر طبقات متعددة.
 */
export function isApiError(value: unknown): value is ApiError {
  if (!value || typeof value !== 'object') {
    return false;
  }

  const candidate = value as Partial<ApiError>;
  return (
    typeof candidate.status === 'number' &&
    typeof candidate.title === 'string' &&
    typeof candidate.message === 'string' &&
    typeof candidate.isNetworkError === 'boolean' &&
    typeof candidate.errors === 'object' &&
    candidate.errors !== null
  );
}
