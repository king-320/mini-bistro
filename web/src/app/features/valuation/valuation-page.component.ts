import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, Subject, catchError, switchMap, tap } from 'rxjs';
import { normalizeApiError } from '../../core/http/problem-details.util';
import { ApiError } from '../../core/models/api.models';
import { ValuationReportDto } from '../../core/models/valuation.models';
import { I18nService } from '../../core/services/i18n.service';
import { ReportsApiService } from '../../core/services/reports-api.service';
import { formatCost, formatCurrency, formatQuantity } from '../../core/utils/decimal.util';

/**
 * شاشة تقرير تقييم المخزون المالي (/reports/valuation):
 * تعرض بطاقة الإجمالي الكلي وعدد الأصناف وتوضيح القاعدة 7 (التقريب لمنزلتين قبل الجمع)،
 * وجدول المنتجات بقيم ثابتة من منزلتين عشريتين وصف تذييل tfoot للإجمالي الكلي.
 * لا يُستخدم HttpClient هنا إطلاقاً؛ الطلب عبر ReportsApiService فقط.
 */
@Component({
  selector: 'app-valuation-page',
  templateUrl: './valuation-page.component.html',
  styleUrl: './valuation-page.component.css'
})
export class ValuationPageComponent {
  protected readonly i18n = inject(I18nService);
  private readonly reportsApi = inject(ReportsApiService);

  protected readonly report = signal<ValuationReportDto | null>(null);
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly items = computed(() => this.report()?.items ?? []);
  protected readonly grandTotal = computed(() => this.report()?.grandTotal ?? 0);

  private readonly load$ = new Subject<void>();

  constructor() {
    this.load$
      .pipe(
        switchMap(() => {
          this.loading.set(true);
          this.error.set(null);

          return this.reportsApi.getValuation().pipe(
            tap((result) => {
              this.report.set(result);
              this.loading.set(false);
            }),
            catchError((error: unknown) => {
              this.error.set(normalizeApiError(error, this.i18n.lang()));
              this.loading.set(false);
              return EMPTY;
            })
          );
        }),
        takeUntilDestroyed()
      )
      .subscribe();

    this.reload();
  }

  protected reload(): void {
    this.load$.next();
  }

  protected qty(value: number): string {
    return formatQuantity(value);
  }

  protected cost(value: number): string {
    return formatCost(value);
  }

  protected money(value: number): string {
    return formatCurrency(value);
  }
}
