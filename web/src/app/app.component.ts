import { Location } from '@angular/common';
import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';
import { I18nService } from './core/services/i18n.service';
import { NotificationService } from './core/services/notification.service';

const SIDEBAR_COLLAPSED_KEY = 'ministock-sidebar-collapsed';

/**
 * الإطار العام للتطبيق (App Shell):
 * يعرض قائمة تنقل جانبية قابلة للطيّ والإظهار على سطح المكتب (تُحفَظ حالتها في localStorage)
 * ومتجاوبة كدرج جانبي على الشاشات الصغيرة، مع التموضع التلقائي في RTL و LTR،
 * وزر التبديل الفوري للغة، وزر رجوع موحّد يتتبّع سجل التنقل الداخلي، ومنطقة عرض الصفحة الحالية، وإشعارات Toast.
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
  private readonly router = inject(Router);
  private readonly location = inject(Location);
  private readonly destroyRef = inject(DestroyRef);

  /** حالة فتح أو إغلاق القائمة الجانبية على الشاشات الصغيرة. */
  protected readonly mobileNavOpen = signal(false);

  /** حالة طيّ أو إظهار القائمة الجانبية على سطح المكتب (مع حفظ التفضيل محلياً). */
  protected readonly sidebarCollapsed = signal<boolean>(this.readInitialCollapsed());

  /** مكدّس مسارات التنقل الداخلي داخل التطبيق لمزامنة زر الرجوع مع زر المتصفح. */
  private readonly navHistory = signal<string[]>([]);

  /** المسار الحالي النشط داخل التطبيق. */
  private readonly currentUrl = signal<string>(this.router.url);

  /** يتحقق إن كان هناك أكثر من صفحة واحدة في سجل التنقل الداخلي. */
  protected readonly hasPreviousPage = computed(() => this.navHistory().length > 1);

  /** يتحقق إن كان المسار الحالي هو صفحة المنتجات الرئيسية. */
  protected readonly isProductsPage = computed(() => {
    const path = this.currentUrl().split('?')[0].split('#')[0];
    return path === '/products' || path === '/' || path === '';
  });

  /** يُظهر زر الرجوع على كل الصفحات الفرعية، وعلى /products فقط إذا كانت هناك صفحة سابقة في السجل الداخلي. */
  protected readonly showBackButton = computed(
    () => !this.isProductsPage() || this.hasPreviousPage()
  );

  /** يتحقق إن كان المسار الحالي ضمن شاشة سجل الحركات (/movements أو /products/:id/movements). */
  protected readonly isMovementsRoute = computed(() => {
    const url = this.currentUrl();
    return /^\/movements(?:[/?#]|$)/.test(url) || /^\/products\/\d+\/movements(?:[/?#]|$)/.test(url);
  });

  /** اتجاه سهم الرجوع وفق لغة الواجهة (→ في العربية RTL، و ← في الإنجليزية LTR). */
  protected readonly backArrow = computed(() => (this.i18n.isRtl() ? '→' : '←'));

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe((event) => {
        const url = event.urlAfterRedirects;
        this.currentUrl.set(url);
        this.navHistory.update((history) => {
          if (history.length === 0) {
            return [url];
          }
          if (history[history.length - 1] === url) {
            return history;
          }
          if (history.length >= 2 && history[history.length - 2] === url) {
            return history.slice(0, -1);
          }
          return [...history, url];
        });
      });
  }

  /**
   * يرجع إلى الصفحة السابقة داخل سجل التطبيق إن وُجدت،
   * وإلا ينتقل بأمان إلى /products حتى لا يغادر المستخدم التطبيق عند فتح رابط فرعي مباشرةً.
   */
  protected goBack(): void {
    if (this.hasPreviousPage()) {
      this.location.back();
      return;
    }

    void this.router.navigateByUrl('/products');
  }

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
