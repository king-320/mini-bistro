import { Routes } from '@angular/router';

// تحميل كسول (Lazy Loading) لجميع الشاشات لتقليل حجم الحزمة الابتدائية وتحقيق أفضل ممارسات المعمارية
export const routes: Routes = [
  { path: '', redirectTo: 'order', pathMatch: 'full' },
  {
    path: 'order',
    loadComponent: () =>
      import('./features/order/order-page.component').then((m) => m.OrderPageComponent),
    title: 'Order & Menu — Mini Bistro',
  },
  {
    path: 'menu-admin',
    loadComponent: () =>
      import('./features/menu-admin/menu-admin-page.component').then((m) => m.MenuAdminPageComponent),
    title: 'Manage Menu — Mini Bistro',
  },
  {
    path: 'orders',
    loadComponent: () =>
      import('./features/orders/orders-page.component').then((m) => m.OrdersPageComponent),
    title: 'Orders History — Mini Bistro',
  },
  { path: '**', redirectTo: 'order' },
];