import { Component, input } from '@angular/core';

/**
 * يعرض رسائل الخطأ (المحلية والقادمة من الخادم) تحت حقل النموذج بشكل موحّد.
 */
@Component({
  selector: 'app-field-errors',
  template: `
    @for (message of messages(); track $index) {
      <p class="field-error" role="alert">{{ message }}</p>
    }
  `
})
export class FieldErrorsComponent {
  /** قائمة الرسائل المراد عرضها (فارغة = لا يُعرض شيء). */
  readonly messages = input<string[]>([]);
}
