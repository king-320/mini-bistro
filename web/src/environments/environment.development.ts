/**
 * إعدادات بيئة التطوير المحلية (تُستبدل بـ environment.ts عبر fileReplacements في angular.json).
 * تشير مباشرةً إلى منفذ http المعتمد في launchSettings.json (http://localhost:5217)
 * حيث فعّلت الواجهة الخلفية سياسة CORS للنطاق http://localhost:4200.
 */
export const environment = {
  production: false,
  apiBaseUrl: 'http://localhost:5217'
};
