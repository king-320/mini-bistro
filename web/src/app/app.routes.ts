import { Routes } from '@angular/router';

/**
 * جدول المسارات الرسمي للتطبيق (جميع الشاشات محمّلة كسولاً عبر loadComponent).
 * يستخدم مسارا الاستلام والصرف نفس المكوّن القابل لإعادة الاستخدام بوضعين مختلفين عبر data.mode.
 */
export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'products'
  },
  {
    path: 'products',
    loadComponent: () =>
      import('./features/products/products-page.component').then((m) => m.ProductsPageComponent)
  },
  {
    path: 'stock/receive',
    data: { mode: 'receive' },
    loadComponent: () =>
      import('./features/stock/stock-operation-page.component').then((m) => m.StockOperationPageComponent)
  },
  {
    path: 'stock/issue',
    data: { mode: 'issue' },
    loadComponent: () =>
      import('./features/stock/stock-operation-page.component').then((m) => m.StockOperationPageComponent)
  },
  {
    path: 'movements',
    loadComponent: () =>
      import('./features/movements/movements-page.component').then((m) => m.MovementsPageComponent)
  },
  {
    path: 'products/:id/movements',
    loadComponent: () =>
      import('./features/movements/movements-page.component').then((m) => m.MovementsPageComponent)
  },
  {
    path: 'reports/valuation',
    loadComponent: () =>
      import('./features/valuation/valuation-page.component').then((m) => m.ValuationPageComponent)
  },
  {
    path: '**',
    redirectTo: 'products'
  }
];
