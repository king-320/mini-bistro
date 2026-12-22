import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { EMPTY, Subject, catchError, distinctUntilChanged, map, switchMap, tap } from 'rxjs';
import { normalizeApiError } from '../../core/http/problem-details.util';
import { ApiError, isApiError } from '../../core/models/api.models';
import { ProductDto } from '../../core/models/product.models';
import { MovementType, StockMovementDto } from '../../core/models/stock.models';
import { I18nService } from '../../core/services/i18n.service';
import { ProductsApiService } from '../../core/services/products-api.service';
import {
  formatCost,
  formatDateTime,
  formatQuantity,
  formatSignedQuantity
} from '../../core/utils/decimal.util';

interface MovementsQuery {
  productId: number;
  page: number;
  pageSize: number;
}

const PRODUCTS_DROPDOWN_PAGE_SIZE = 100;
const POSITIVE_INT_PATTERN = /^\d+$/;

/**
 * شاشة سجل حركات المخزون (/movements و /products/:id/movements):
 * - تقرأ معرّف المنتج تفاعلياً من ActivatedRoute.paramMap (وليس snapshot).
 * - تتحقق من صلاحية المعرّف (رقم صحيح موجب) محلياً، وتُرسل المعرّفات الرقمية غير الموجودة للخادم لإظهار 404.
 * - تدعم عرض حركات أي منتج رقمي صالح حتى لو كان خارج أول 100 عنصر في القائمة المنسدلة.
 * لا يُستخدم HttpClient هنا إطلاقاً؛ كل الطلبات عبر ProductsApiService فقط.
 */
@Component({
  selector: 'app-movements-page',
  templateUrl: './movements-page.component.html',
  styleUrl: './movements-page.component.css'
})
export class MovementsPageComponent {
  protected readonly i18n = inject(I18nService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly productsApi = inject(ProductsApiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly pageSizeOptions = [5, 10, 20, 50] as const;

  protected readonly products = signal<ProductDto[]>([]);
  protected readonly productsTotalCount = signal(0);
  protected readonly productsLoading = signal(false);
  protected readonly productsError = signal<ApiError | null>(null);
  protected readonly productsTruncated = computed(
    () => this.productsTotalCount() > this.products().length
  );

  protected readonly selectedProductId = signal<number | null>(null);
  protected readonly invalidRouteId = signal(false);

  protected readonly items = signal<StockMovementDto[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly page = signal(1);
  protected readonly pageSize = signal(10);
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.totalCount() / this.pageSize()))
  );
  protected readonly rangeFrom = computed(() =>
    this.totalCount() === 0 ? 0 : (this.page() - 1) * this.pageSize() + 1
  );
  protected readonly rangeTo = computed(() =>
    Math.min(this.page() * this.pageSize(), this.totalCount())
  );

  /** بيانات المنتج المعروض: من قائمة المنتجات، أو من أول حركة عائدة إذا كان خارج أول 100. */
  protected readonly activeProductSummary = computed(() => {
    const id = this.selectedProductId();
    if (!id) {
      return null;
    }

    const fromList = this.products().find((p) => p.id === id);
    if (fromList) {
      return {
        code: fromList.code,
        name: fromList.name,
        quantityOnHand: fromList.quantityOnHand,
        unit: fromList.unit,
        averageCost: fromList.averageCost,
        inDropdown: true
      };
    }

    const firstMovement = this.items()[0];
    if (firstMovement && firstMovement.productId === id) {
      return {
        code: firstMovement.productCode,
        name: firstMovement.productName,
        quantityOnHand: null,
        unit: '',
        averageCost: null,
        inDropdown: false
      };
    }

    return null;
  });

  private readonly load$ = new Subject<MovementsQuery>();

  constructor() {
    // تدفّق جلب الحركات: switchMap يلغي الطلب الأقدم، و loading يُضبط داخل tap/catchError فقط.
    this.load$
      .pipe(
        switchMap((query) => {
          this.loading.set(true);
          this.error.set(null);

          return this.productsApi
            .getMovements(query.productId, query.page, query.pageSize)
            .pipe(
              tap((result) => {
                this.items.set(result.items);
                this.totalCount.set(result.totalCount);
                this.page.set(result.page);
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

    // قراءة معرّف المنتج تفاعلياً من paramMap مع إعادة التصفية عند الانتقال بين المنتجات.
    this.route.paramMap
      .pipe(
        map((params) => params.get('id')),
        distinctUntilChanged(),
        takeUntilDestroyed()
      )
      .subscribe((rawId) => this.handleRouteProductId(rawId));

    this.loadProducts();
  }

  protected loadProducts(): void {
    this.productsLoading.set(true);
    this.productsError.set(null);

    this.productsApi
      .getPaged({ page: 1, pageSize: PRODUCTS_DROPDOWN_PAGE_SIZE })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (result) => {
          this.products.set(result.items);
          this.productsTotalCount.set(result.totalCount);
          this.productsLoading.set(false);
        },
        error: (error: unknown) => {
          if (isApiError(error)) {
            this.productsError.set(error);
          }
          this.productsLoading.set(false);
        }
      });
  }

  protected onProductSelect(event: Event): void {
    const rawValue = (event.target as HTMLSelectElement).value;
    if (!rawValue) {
      this.goBackToSelector();
      return;
    }

    const id = Number(rawValue);
    if (Number.isSafeInteger(id) && id > 0) {
      void this.router.navigate(['/products', id, 'movements']);
    }
  }

  protected goBackToSelector(): void {
    void this.router.navigate(['/movements']);
  }

  protected onPageSizeChange(event: Event): void {
    this.pageSize.set(Number((event.target as HTMLSelectElement).value));
    this.page.set(1);
    this.reload();
  }

  protected goToPage(target: number): void {
    if (target < 1 || target > this.totalPages() || target === this.page()) {
      return;
    }

    this.page.set(target);
    this.reload();
  }

  protected reload(): void {
    const productId = this.selectedProductId();
    if (!productId) {
      return;
    }

    this.load$.next({
      productId,
      page: this.page(),
      pageSize: this.pageSize()
    });
  }

  protected dateText(isoUtc: string): string {
    return formatDateTime(isoUtc, this.i18n.lang());
  }

  protected signedQty(value: number): string {
    return formatSignedQuantity(value);
  }

  protected qty(value: number): string {
    return formatQuantity(value);
  }

  protected cost(value: number): string {
    return formatCost(value);
  }

  protected typeLabel(type: MovementType): string {
    if (type === 'Receive') {
      return this.i18n.t('typeReceive');
    }
    return type === 'Issue' ? this.i18n.t('typeIssue') : this.i18n.t('typeAdjust');
  }

  protected typeBadgeClass(type: MovementType): string {
    if (type === 'Receive') {
      return 'badge badge-receive';
    }
    return type === 'Issue' ? 'badge badge-issue' : 'badge badge-adjust';
  }

  private handleRouteProductId(rawId: string | null): void {
    this.items.set([]);
    this.totalCount.set(0);
    this.error.set(null);
    this.page.set(1);

    if (rawId === null) {
      this.invalidRouteId.set(false);
      this.selectedProductId.set(null);
      this.loading.set(false);
      return;
    }

    const parsed = POSITIVE_INT_PATTERN.test(rawId) ? Number(rawId) : NaN;
    if (!Number.isSafeInteger(parsed) || parsed <= 0) {
      this.invalidRouteId.set(true);
      this.selectedProductId.set(null);
      this.loading.set(false);
      return;
    }

    this.invalidRouteId.set(false);
    this.selectedProductId.set(parsed);
    this.reload();
  }
}
