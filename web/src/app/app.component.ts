import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { I18nService } from './core/services/i18n.service';
import { NotificationService } from './core/services/notification.service';

const SIDEBAR_COLLAPSED_KEY = 'ministock-sidebar-collapsed';

/**
 * الإطار العام للتطبيق (App Shell):
 * يعرض قائمة تنقل جانبية قابلة للطيّ والإظهار على سطح المكتب (تُحفَظ حالتها في localStorage)
 * ومتجاوبة كدرج جانبي على الشاشات الصغيرة، مع التموضع التلقائي في RTL و LTR،
 * وزر التبديل الفوري للغة، ومنطقة عرض الصفحة الحالية، ومنطقة إشعارات Toast.
 */
@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css',
  host: {
    '(document:keydown.escape)': 'closeMobileNav()'
  }
})
export class App {
  protected readonly i18n = inject(I18nService);
  protected readonly notifications = inject(NotificationService);

  /** حالة فتح أو إغلاق القائمة الجانبية على الشاشات الصغيرة. */
  protected readonly mobileNavOpen = signal(false);

  /** حالة طيّ أو إظهار القائمة الجانبية على سطح المكتب (مع حفظ التفضيل محلياً). */
  protected readonly sidebarCollapsed = signal<boolean>(this.readInitialCollapsed());

  /** يبدّل حالة القائمة الجانبية على الشاشات الصغيرة. */
  protected toggleMobileNav(): void {
    this.mobileNavOpen.update((isOpen) => !isOpen);
  }

  /** يغلق القائمة الجانبية على الشاشات الصغيرة (عند التنقل أو الضغط على Esc أو الخلفية). */
  protected closeMobileNav(): void {
    this.mobileNavOpen.set(false);
  }

  /** يطوي القائمة الجانبية إلى شريط أيقونات أنيق أو يعيد إظهارها كاملةً. */
  protected toggleSidebarCollapsed(): void {
    const next = !this.sidebarCollapsed();
    this.sidebarCollapsed.set(next);
    try {
      localStorage.setItem(SIDEBAR_COLLAPSED_KEY, String(next));
    } catch {
      // تجاهل أخطاء التخزين في التصفح الخاص أو البيئات المقيّدة.
    }
  }

  /** يقرأ حالة الطيّ المحفوظة مسبقاً بأمان دون رمي استثناءات عند غياب localStorage. */
  private readInitialCollapsed(): boolean {
    try {
      return localStorage.getItem(SIDEBAR_COLLAPSED_KEY) === 'true';
    } catch {
      return false;
    }
  }
}
