import { Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { ApiError, isApiError } from '../../../core/models/api.models';
import { ProductDto } from '../../../core/models/product.models';
import { I18nService } from '../../../core/services/i18n.service';
import { ProductsApiService } from '../../../core/services/products-api.service';
import { ModalShellComponent } from '../../../shared/ui/modal-shell.component';

/**
 * نافذة تأكيد حذف منتج (بديل مخصص لـ window.confirm تدعم RTL/LTR).
 * تمنع الضغط المزدوج أثناء الحذف، وتبقى مفتوحة عند فشل الطلب (مثل 409 لوجود حركات)
 * لتعرض رسالة الخادم ومعرّف التتبع بوضوح.
 */
@Component({
  selector: 'app-delete-product-modal',
  imports: [ModalShellComponent],
  template: `
    <app-modal-shell [title]="i18n.t('deleteTitle')" [busy]="isDeleting()" (closed)="closed.emit()">
      @if (error(); as err) {
        <div class="alert alert-error" role="alert">
          <strong>{{ err.title }}</strong>
          <span>{{ err.message }}</span>
          @if (err.traceId) {
            <small>{{ i18n.t('traceIdLabel') }}: {{ err.traceId }}</small>
          }
        </div>
      }

      <p class="confirm-text">{{ confirmText() }}</p>
      <p class="field-hint">{{ i18n.t('deleteHint') }}</p>

      <div class="modal-actions">
        <button type="button" class="btn btn-secondary" [disabled]="isDeleting()" (click)="closed.emit()">
          {{ i18n.t('cancel') }}
        </button>
        <button type="button" class="btn btn-danger" [disabled]="isDeleting()" (click)="confirmDelete()">
          {{ isDeleting() ? i18n.t('saving') : i18n.t('deleteSubmit') }}
        </button>
      </div>
    </app-modal-shell>
  `
})
export class DeleteProductModalComponent {
  protected readonly i18n = inject(I18nService);
  private readonly productsApi = inject(ProductsApiService);
  private readonly destroyRef = inject(DestroyRef);

  /** المنتج المراد حذفه. */
  readonly product = input.required<ProductDto>();

  /** يُطلق بعد نجاح الحذف. */
  readonly deleted = output<void>();

  /** يُطلق عند إغلاق النافذة. */
  readonly closed = output<void>();

  protected readonly isDeleting = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly confirmText = computed(() =>
    this.i18n.tf('deleteConfirm', this.product().name, this.product().code)
  );

  /** ينفّذ الحذف مع منع الضغط المزدوج؛ عند الفشل تبقى النافذة مفتوحة وتعرض الخطأ. */
  protected confirmDelete(): void {
    if (this.isDeleting()) {
      return;
    }

    this.error.set(null);
    this.isDeleting.set(true);

    this.productsApi
      .delete(this.product().id)
      .pipe(
        finalize(() => this.isDeleting.set(false)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: () => this.deleted.emit(),
        error: (error: unknown) => {
          if (isApiError(error)) {
            this.error.set(error);
          }
        }
      });
  }
}
