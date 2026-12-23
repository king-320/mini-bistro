import { Location } from '@angular/common';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { App } from './app.component';
import { I18nService } from './core/services/i18n.service';

@Component({ standalone: true, template: '<p>dummy</p>' })
class DummyPageComponent {}

/**
 * اختبارات وحدة لزر الرجوع الموحّد وسجل التنقل الداخلي داخل الإطار العام (App Shell).
 */
describe('App (Back Button)', () => {
  let fixture: ComponentFixture<App>;
  let router: Router;
  let location: Location;
  let i18n: I18nService;

  beforeEach(async () => {
    localStorage.clear();

    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([
          { path: 'products', component: DummyPageComponent },
          { path: 'products/:id/movements', component: DummyPageComponent },
          { path: 'movements', component: DummyPageComponent },
          { path: 'stock/receive', component: DummyPageComponent },
          { path: 'reports/valuation', component: DummyPageComponent },
          { path: '', redirectTo: 'products', pathMatch: 'full' }
        ])
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(App);
    router = TestBed.inject(Router);
    location = TestBed.inject(Location);
    i18n = TestBed.inject(I18nService);
    i18n.setLanguage('ar');
    fixture.detectChanges();
  });

  function getBackButton(): HTMLButtonElement | null {
    return fixture.nativeElement.querySelector('.btn-back');
  }

  it('يُخفي زر الرجوع إذا كانت /products هي أول صفحة يفتحها المستخدم', async () => {
    await router.navigateByUrl('/products');
    fixture.detectChanges();

    expect(getBackButton()).toBeNull();
  });

  it('يُظهر زر الرجوع عند فتح صفحة فرعية مباشرةً ويوجه إلى /products كمسار بديل آمن', async () => {
    await router.navigateByUrl('/stock/receive');
    fixture.detectChanges();

    const button = getBackButton();
    expect(button).not.toBeNull();
    expect(button?.textContent).toContain('رجوع');
    expect(button?.textContent).toContain('→');

    const backSpy = vi.spyOn(location, 'back');
    const navigateSpy = vi.spyOn(router, 'navigateByUrl');

    button?.click();
    await fixture.whenStable();

    expect(backSpy).not.toHaveBeenCalled();
    expect(navigateSpy).toHaveBeenCalledWith('/products');
  });

  it('يتتبع السجل الداخلي ويستدعي Location.back() ويُظهر الزر على /products عند وجود صفحة سابقة', async () => {
    await router.navigateByUrl('/stock/receive');
    await router.navigateByUrl('/products');
    fixture.detectChanges();

    const button = getBackButton();
    expect(button).not.toBeNull();

    const backSpy = vi.spyOn(location, 'back').mockImplementation(() => {
      void router.navigateByUrl('/stock/receive');
    });

    button?.click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(backSpy).toHaveBeenCalledTimes(1);
    expect(router.url).toBe('/stock/receive');
    // بعد حذف الصفحة الأخيرة من المكدّس يصبح هناك عنصر واحد فقط (/stock/receive)
    expect(getBackButton()).not.toBeNull();
  });

  it('يعكس اتجاه السهم والنص فورياً عند التبديل بين العربية (RTL) والإنجليزية (LTR)', async () => {
    await router.navigateByUrl('/reports/valuation');
    fixture.detectChanges();

    expect(getBackButton()?.textContent).toContain('→');
    expect(getBackButton()?.textContent).toContain('رجوع');

    i18n.setLanguage('en');
    fixture.detectChanges();

    expect(getBackButton()?.textContent).toContain('←');
    expect(getBackButton()?.textContent).toContain('Back');
  });

  it('يميّز رابط سجل الحركات ولا يميّز رابط المنتجات عند فتح /products/3/movements', async () => {
    await router.navigateByUrl('/products/3/movements');
    fixture.detectChanges();

    const productsLink = fixture.nativeElement.querySelector('a[href="/products"]');
    const movementsLink = fixture.nativeElement.querySelector('a[href="/movements"]');

    expect(productsLink?.classList.contains('is-active')).toBe(false);
    expect(movementsLink?.classList.contains('is-active')).toBe(true);
  });
});
