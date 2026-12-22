import { Component, ElementRef, afterNextRender, inject, input, output, viewChild } from '@angular/core';
import { I18nService } from '../../core/services/i18n.service';

let nextModalId = 0;

/**
 * إطار نافذة منبثقة مشترك (Modal Shell) بدون مكتبات:
 * - role="dialog" و aria-modal="true" مع ربط العنوان عبر aria-labelledby.
 * - الإغلاق بمفتاح Esc أو بالنقر على الخلفية أو بزر ×، ويُمنع كله أثناء busy (الحفظ جارٍ).
 * - يُنقل التركيز تلقائياً إلى أول حقل إدخال عند الفتح.
 * - الخلفية تُغلق فقط إذا بدأ الضغط وانتهى عليها (حتى لا تُغلق عند سحب تحديد نص داخل الحقول).
 */
@Component({
  selector: 'app-modal-shell',
  host: { '(document:keydown.escape)': 'requestClose()' },
  template: `
    <div class="modal-backdrop" (mousedown)="onBackdropMouseDown($event)" (click)="onBackdropClick($event)">
      <div
        #dialog
        class="modal-dialog"
        role="dialog"
        aria-modal="true"
        tabindex="-1"
        [attr.aria-labelledby]="titleId"
        [attr.aria-busy]="busy()"
      >
        <header class="modal-header">
          <h2 class="modal-title" [id]="titleId">{{ title() }}</h2>
          <button
            type="button"
            class="modal-close"
            [disabled]="busy()"
            (click)="requestClose()"
            [attr.aria-label]="i18n.t('close')"
          >
            ×
          </button>
        </header>
        <div class="modal-body">
          <ng-content />
        </div>
      </div>
    </div>
  `
})
export class ModalShellComponent {
  protected readonly i18n = inject(I18nService);
  protected readonly titleId = `modal-title-${nextModalId++}`;

  /** عنوان النافذة. */
  readonly title = input.required<string>();

  /** عند true (أثناء الحفظ) تُمنع كل طرق الإغلاق. */
  readonly busy = input(false);

  /** يُطلق عند طلب الإغلاق المسموح به. */
  readonly closed = output<void>();

  private readonly dialog = viewChild.required<ElementRef<HTMLElement>>('dialog');
  private backdropPressed = false;

  constructor() {
    afterNextRender(() => {
      const element = this.dialog().nativeElement;
      const firstField = element.querySelector<HTMLElement>(
        'input:not([disabled]), textarea:not([disabled]), select:not([disabled])'
      );
      (firstField ?? element).focus();
    });
  }

  /** يطلب الإغلاق إن لم تكن النافذة مشغولة. */
  protected requestClose(): void {
    if (!this.busy()) {
      this.closed.emit();
    }
  }

  protected onBackdropMouseDown(event: MouseEvent): void {
    this.backdropPressed = event.target === event.currentTarget;
  }

  protected onBackdropClick(event: MouseEvent): void {
    if (this.backdropPressed && event.target === event.currentTarget) {
      this.requestClose();
    }

    this.backdropPressed = false;
  }
}
