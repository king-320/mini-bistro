import { computed, effect, Injectable, signal } from '@angular/core';
import { AppLang, TranslationKey, TRANSLATIONS } from '../i18n/translations';
import { MenuCategory } from '../models/menu.models';

const STORAGE_KEY = 'minibistro_lang';

// خدمة مركزية لإدارة اللغة الحالية وتحديث اتجاه الصفحة (RTL/LTR) تلقائياً عبر Signals
@Injectable({ providedIn: 'root' })
export class I18nService {
  readonly lang = signal<AppLang>(this.readStoredLang());
  readonly isRtl = computed(() => this.lang() === 'ar');

  constructor() {
    // مزامنة اتجاه المستند واللغة المخزنة تلقائياً عند كل تغيير في إشارة اللغة
    effect(() => {
      const current = this.lang();
      document.documentElement.lang = current;
      document.documentElement.dir = current === 'ar' ? 'rtl' : 'ltr';
      try {
        localStorage.setItem(STORAGE_KEY, current);
      } catch {
        // تجاهل خطأ التخزين في حال كان المتصفح في وضع التصفح الخاص المقيد
      }
    });
  }

  // التبديل المباشر بين العربية والإنجليزية
  toggleLanguage(): void {
    this.lang.update((current) => (current === 'ar' ? 'en' : 'ar'));
  }

  // استرجاع النص المترجم مع دعم استبدال المتغيرات مثل {{count}} و {{id}}
  t(key: TranslationKey, params?: Record<string, string | number>): string {
    const dictionary = TRANSLATIONS[this.lang()];
    let text: string = dictionary[key] ?? key;

    if (params) {
      for (const [paramKey, paramValue] of Object.entries(params)) {
        text = text.replaceAll(`{{${paramKey}}}`, String(paramValue));
      }
    }

    return text;
  }

  // ترجمة اسم التصنيف للعرض فقط مع بقاء القيمة البرمجية المرسلة للـ API كما هي ('Food' | 'Drink')
  categoryLabel(category: MenuCategory): string {
    return category === 'Food' ? this.t('common.food') : this.t('common.drink');
  }

  private readStoredLang(): AppLang {
    try {
      const saved = localStorage.getItem(STORAGE_KEY);
      if (saved === 'ar' || saved === 'en') {
        return saved;
      }
    } catch {
      // تجاهل أي خطأ قراءة
    }
    return 'ar';
  }
}