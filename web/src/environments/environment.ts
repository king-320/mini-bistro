/**
 * إعدادات البيئة الافتراضية (الإنتاج).
 * يُبقَى apiBaseUrl على http://localhost:5217 حالياً لسهولة التشغيل والتقييم المحلي؛
 * يجب تغييره إلى عنوان الخادم الفعلي عند النشر في بيئة الإنتاج.
 */
export const environment = {
  production: true,
  apiBaseUrl: 'http://localhost:5217'
};
