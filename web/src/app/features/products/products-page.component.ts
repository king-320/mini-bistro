import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { EMPTY, Subject, catchError, debounceTime, filter, map, switchMap, tap } from 'rxjs';
import { ApiError } from '../../core/models/api.models';
import { ProductDto, ProductQueryParameters } from '../../core/models/product.models';
import { StockAdjustResultDto } from '../../core/models/stock.models';
import { normalizeApiError } from '../../core/http/problem-details.util';
import { I18nService } from '../../core/services/i18n.service';
import { NotificationService } from '../../core/services/notification.service';
import { ProductsApiService } from '../../core/services/products-api.service';
import { formatCost, formatQuantity } from '../../core/utils/decimal.util';
import { AdjustStockModalComponent } from './components/adjust-stock-modal.component';
import { DeleteProductModalComponent } from './components/delete-product-modal.component';
import { ProductFormModalComponent } from './components/product-form-modal.component';

/** حالة نافذة الإضافة/التعديل المفتوحة. */
interface FormModalState {
  mode: 'create' | 'edit';
  product: ProductDto | null;
}

/**
 * شاشة المنتجات (/products): بحث مؤجل، فلتر المخزون المنخفض، ترقيم، وإضافة/تعديل/حذف/جرد.
 * تدفّق البيانات: Subject واحد (load$) يغذّي switchMap إلى ProductsApiService.getPaged فيُلغى أي طلب
 * قديم عند وصول طلب أحدث؛ ويُعالَج الخطأ داخل switchMap حتى لا ينتهي التدفق بعد أول فشل.
 * لا يُستخدم HttpClient هنا إطلاقاً، وكل الاشتراكات تنتهي تلقائياً عبر takeUntilDestroyed.
 */
@Component({
  selector: 'app-products-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ProductFormModalComponent,
    AdjustStockModalComponent,
    DeleteProductModalComponent
  ],
  templateUrl: './products-page.component.html',
  styleUrl: './products-page.component.css'
})
export class ProductsPageComponent {
  protected readonly i18n = inject(I18nService);
  private readonly productsApi = inject(ProductsApiService);
  private readonly notifications = inject(NotificationService);

  protected readonly pageSizeOptions = [5, 10, 20, 50] as const;
  protected readonly searchControl = new FormControl('', { nonNullable: true });

  protected readonly items = signal<ProductDto[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly page = signal(1);
  protected readonly pageSize = signal<number>(10);
  protected readonly searchTerm = signal('');
  protected readonly lowStockOnly = signal(false);
  protected readonly loading = signal(false);
  protected readonly error = signal<ApiError | null>(null);

  protected readonly formModal = signal<FormModalState | null>(null);
  protected readonly adjustTarget = signal<ProductDto | null>(null);
  protected readonly deleteTarget = signal<ProductDto | null>(null);

  /** PagedResult لا يحتوي totalPages فنحسبها محلياً. */
  protected readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.totalCount() / this.pageSize()))
  );
  protected readonly rangeFrom = computed(() =>
    this.totalCount() === 0 ? 0 : (this.page() - 1) * this.pageSize() + 1
  );
  protected readonly rangeTo = computed(() =>
    Math.min(this.page() * this.pageSize(), this.totalCount())
  );
  protected readonly hasActiveFilters = computed(
    () => this.searchTerm() !== '' || this.lowStockOnly()
  );

  private readonly load$ = new Subject<ProductQueryParameters>();

  constructor() {
    // تدفّق الجلب: switchMap يلغي الطلب القديم، و loading يُضبط داخل next/catchError للطلب الداخلي
    // (لا في finalize) حتى لا يطفئ طلبٌ ملغى مؤشر التحميل الخاص بالطلب الأحدث.
    this.load$
      .pipe(
        switchMap((query) => {
          this.loading.set(true);
          this.error.set(null);

          return this.productsApi.getPaged(query).pipe(
            tap((result) => {
              const lastPage = Math.max(1, Math.ceil(result.totalCount / result.pageSize));
              if (result.items.length === 0 && result.totalCount > 0 && result.page > lastPage) {
                // الصفحة الحالية أصبحت خارج النطاق (مثلاً بعد حذف): ارجع لآخر صفحة صالحة.
                this.page.set(lastPage);
                this.reload();
                return;
              }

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

    // البحث المؤجل: 300ms ثم trim. المقارنة تتم مع signal الحالة (searchTerm) بدلاً من distinctUntilChanged
    // حتى يستطيع المستخدم إعادة كتابة نفس الكلمة مباشرةً بعد "مسح الفلاتر" دون أن تُبتلع.
    this.searchControl.valueChanges
      .pipe(
        debounceTime(300),
        map((value) => value.trim()),
        filter((term) => term !== this.searchTerm()),
        takeUntilDestroyed()
      )
      .subscribe((term) => {
        this.searchTerm.set(term);
        this.page.set(1);
        this.reload();
      });

    this.reload();
  }

  protected qty(value: number): string {
    return formatQuantity(value);
  }

  protected cost(value: number): string {
    return formatCost(value);
  }

  /** يعيد جلب الصفحة الحالية بالمعاملات الحالية (بحث/فلتر/ترقيم). */
  protected reload(): void {
    this.load$.next({
      search: this.searchTerm(),
      lowStockOnly: this.lowStockOnly(),
      page: this.page(),
      pageSize: this.pageSize()
    });
  }

  protected onLowStockChange(event: Event): void {
    this.lowStockOnly.set((event.target as HTMLInputElement).checked);
    this.page.set(1);
    this.reload();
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

  /**
   * يمسح البحث والفلتر ويعود للصفحة 1 فوراً. يُضبط searchTerm أولاً ثم searchControl بقيمة فارغة (مع إطلاق الحدث)
   * كي يُلغي أي بحث معلّق في debounce، ويُصفّيه الفلتر لأن searchTerm صار فارغاً أصلاً.
   */
  protected clearFilters(): void {
    this.searchTerm.set('');
    this.lowStockOnly.set(false);
    this.page.set(1);
    this.searchControl.setValue('');
    this.reload();
  }

  protected openCreate(): void {
    this.formModal.set({ mode: 'create', product: null });
  }

  protected openEdit(product: ProductDto): void {
    this.formModal.set({ mode: 'edit', product });
  }

  protected onProductSaved(product: ProductDto): void {
    const mode = this.formModal()?.mode;
    this.formModal.set(null);
    this.notifications.success(
      this.i18n.tf(mode === 'edit' ? 'msgProductUpdated' : 'msgProductCreated', product.code)
    );
    this.reload();
  }

  protected onAdjusted(result: StockAdjustResultDto): void {
    this.adjustTarget.set(null);
    this.notifications.success(this.i18n.tf('msgAdjusted', result.product.code));
    this.reload();
  }

  protected onDeleted(): void {
    const deleted = this.deleteTarget();
    this.deleteTarget.set(null);

    // إن حُذف آخر عنصر في صفحة غير الأولى نعود للصفحة السابقة لتجنب صفحة فارغة.
    if (this.items().length === 1 && this.page() > 1) {
      this.page.update((current) => current - 1);
    }

    if (deleted) {
      this.notifications.success(this.i18n.tf('msgProductDeleted', deleted.code));
    }

    this.reload();
  }
}
