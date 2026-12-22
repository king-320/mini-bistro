import { Injectable, computed, signal } from '@angular/core';
import { SupportedLang, TRANSLATIONS, TranslationKey } from './translations';

const LANGUAGE_STORAGE_KEY = 'ministock.lang';

/**
 * خدمة إدارة لغة الواجهة واتجاه الصفحة (AR RTL / EN LTR) باستخدام Angular Signals.
 * تعتمد اللغة العربية ('ar') كافتراضي، وتحفظ اختيار المستخدم داخل localStorage بأمان (try/catch)،
 * وتحدّث سمات document.documentElement.dir و document.documentElement.lang فوراً عند التهيئة وعند التبديل.
 */
@Injectable({ providedIn: 'root' })
export class I18nService {
  private readonly langSignal = signal<SupportedLang>(this.readInitialLanguage());

  /** اللغة الحالية للقراءة فقط. */
  readonly lang = this.langSignal.asReadonly();

  /** اتجاه الصفحة الحالي ('rtl' للعربية و 'ltr' للإنجليزية). */
  readonly dir = computed<'rtl' | 'ltr'>(() => (this.langSignal() === 'ar' ? 'rtl' : 'ltr'));

  /** مؤشر سريع للتحقق إن كانت الواجهة بوضع من اليمين إلى اليسار. */
  readonly isRtl = computed<boolean>(() => this.langSignal() === 'ar');

  constructor() {
    this.applyDocumentDirection(this.langSignal());
  }

  /**
   * يعيّن اللغة الجديدة ويطبّق الاتجاه على عنصر HTML الجذري ويحفظ الاختيار في localStorage.
   */
  setLanguage(language: SupportedLang): void {
    this.langSignal.set(language);
    this.applyDocumentDirection(language);
    this.persistLanguage(language);
  }

  /**
   * يبدّل فورياً بين العربية (RTL) والإنجليزية (LTR).
   */
  toggleLanguage(): void {
    this.setLanguage(this.langSignal() === 'ar' ? 'en' : 'ar');
  }

  /**
   * يعيد النص المترجم للمفتاح المطلوب حسب اللغة النشطة حالياً.
   */
  t(key: TranslationKey): string {
    return TRANSLATIONS[this.langSignal()][key];
  }

  /**
   * يعيد النص المترجم مع تعويض المعاملات {0} و {1} ... بمرور واحد (Single Pass Replace).
   * القيم الناقصة تُستبدل بنص فارغ بدلاً من كلمة undefined.
   */
  tf(key: TranslationKey, ...args: ReadonlyArray<string | number>): string {
    const template: string = this.t(key);
    return template.replace(/\{(\d+)\}/g, (_, i: string) => String(args[Number(i)] ?? ''));
  }

  private readInitialLanguage(): SupportedLang {
    try {
      const saved = globalThis.localStorage?.getItem(LANGUAGE_STORAGE_KEY);
      if (saved === 'ar' || saved === 'en') {
        return saved;
      }
    } catch {
      // تجاهل أخطاء الوصول إلى localStorage (مثل وضع التصفح المقيد) والعودة للعربية الافتراضية.
    }

    return 'ar';
  }

  private persistLanguage(language: SupportedLang): void {
    try {
      globalThis.localStorage?.setItem(LANGUAGE_STORAGE_KEY, language);
    } catch {
      // تجاهل أخطاء التخزين المحلي دون تعطيل عمل الواجهة.
    }
  }

  private applyDocumentDirection(language: SupportedLang): void {
    const root = globalThis.document?.documentElement;
    if (!root) {
      return;
    }

    root.lang = language;
    root.dir = language === 'ar' ? 'rtl' : 'ltr';
  }
}
