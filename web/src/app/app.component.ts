import { Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { I18nService } from './core/services/i18n.service';
import { NotificationService } from './core/services/notification.service';

/**
 * الإطار العام للتطبيق (App Shell):
 * يعرض قائمة تنقل جانبية ثابتة على سطح المكتب ومتجاوبة (درج جانبي) على الشاشات الصغيرة،
 * مع التموضع التلقائي على اليمين في العربية (RTL) وعلى اليسار في الإنجليزية (LTR)،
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

  /** يبدّل حالة القائمة الجانبية على الشاشات الصغيرة. */
  protected toggleMobileNav(): void {
    this.mobileNavOpen.update((isOpen) => !isOpen);
  }

  /** يغلق القائمة الجانبية على الشاشات الصغيرة (عند التنقل أو الضغط على Esc أو الخلفية). */
  protected closeMobileNav(): void {
    this.mobileNavOpen.set(false);
  }
}
