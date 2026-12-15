import { Component, inject, input, output } from '@angular/core';
import { I18nService } from '../../../core/services/i18n.service';

// مكوّن مشترك داخل طبقة shared لإدارة الترقيم بشكل موحد بين شاشات النظام
@Component({
  selector: 'app-pagination',
  template: `
    <div class="pagination">
      <span class="muted">
        {{ i18n.t('common.pageOf', { page: page(), totalPages: totalPages() }) }}
        @if (totalCount() !== null) {
          {{ i18n.t('common.totalItems', { count: totalCount()! }) }}
        }
      </span>
      <div class="pagination-actions">
        <button
          type="button"
          class="btn btn-sm btn-secondary"
          [disabled]="page() <= 1"
          (click)="pageChange.emit(page() - 1)"
        >
          {{ i18n.t('common.previous') }}
        </button>
        <button
          type="button"
          class="btn btn-sm btn-secondary"
          [disabled]="page() >= totalPages()"
          (click)="pageChange.emit(page() + 1)"
        >
          {{ i18n.t('common.next') }}
        </button>
      </div>
    </div>
  `,
})
export class PaginationComponent {
  readonly i18n = inject(I18nService);
  readonly page = input.required<number>();
  readonly totalPages = input.required<number>();
  readonly totalCount = input<number | null>(null);
  readonly pageChange = output<number>();
}