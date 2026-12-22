import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormArray, FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Subject, distinctUntilChanged, finalize, map, takeUntil } from 'rxjs';
import { ApiError, isApiError } from '../../core/models/api.models';
import { ProductDto } from '../../core/models/product.models';
import {
  IssueStockLineRequest,
  ReceiveStockLineRequest,
  StockDocumentResultDto
} from '../../core/models/stock.models';
import { I18nService } from '../../core/services/i18n.service';
import { NotificationService } from '../../core/services/notification.service';
import { ProductsApiService } from '../../core/services/products-api.service';
import { StockApiService } from '../../core/services/stock-api.service';
import { formatCost, formatQuantity, toPlainDecimalString } from '../../core/utils/decimal.util';
import {
  clientErrorMessage,
  getExactServerFieldErrors,
  parseLineErrorKey
} from '../../core/validators/form-errors.util';
import {
  decimalPlacesValidator,
  optionalTrimmedMaxLengthValidator,
  positiveNumberValidator
} from '../../core/validators/stock.validators';
import { FieldErrorsComponent } from '../../shared/ui/field-errors.component';

type StockOperationMode = 'receive' | 'issue';
type LineFieldName = 'productId' | 'quantity' | 'unitCost';

/** يربط كل سطر في FormArray بمعرّف ثابت (rowId) لمنع اختلاط أخطاء الخادم عند حذف سطر. */
interface StockLineRow {
  rowId: number;
  group: FormGroup;
  destroy$: Subject<void>;
}

const PRODUCTS_DROPDOWN_PAGE_SIZE = 100;

/**
 * شاشة الاستلام والصرف الموحّدة (/stock/receive و /stock/issue):
 * - مكوّن واحد قابل لإعادة الاستخدام يقرأ الوضع تفاعلياً من ActivatedRoute.data (وليس snapshot).
 * - في وضع issue يخلو النموذج (FormGroup) والقالب وحمولة الطلب تماماً من حقل unitCost.
 * - أخطاء الخادم للسطور (lines[i].field) تُربط بـ rowId الموافق للفهرس وقت الإرسال وتُمسح تلقائياً عند تعديل الحقل.
 * - عند 409 Conflict (All-or-Nothing) يُعرض الخطأ و traceId مع عدم مسح السطور المدخلة.
 * لا يُستخدم HttpClient هنا إطلاقاً؛ كل الطلبات عبر ProductsApiService و StockApiService فقط.
 */
@Component({
  selector: 'app-stock-operation-page',
  imports: [ReactiveFormsModule, RouterLink, FieldErrorsComponent],
  templateUrl: './stock-operation-page.component.html',
  styleUrl: './stock-operation-page.component.css'
})
export class StockOperationPageComponent {
  protected readonly i18n = inject(I18nService);
  private readonly route = inject(ActivatedRoute);
  private readonly productsApi = inject(ProductsApiService);
  private readonly stockApi = inject(StockApiService);
  private readonly notifications = inject(NotificationService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly mode = signal<StockOperationMode>('receive');
  protected readonly isReceive = computed(() => this.mode() === 'receive');
  protected readonly pageTitle = computed(() =>
    this.isReceive() ? this.i18n.t('receivePageTitle') : this.i18n.t('issuePageTitle')
  );
  protected readonly pageHint = computed(() =>
    this.isReceive() ? this.i18n.t('stockReceiveHint') : this.i18n.t('stockIssueHint')
  );

  protected readonly products = signal<ProductDto[]>([]);
  protected readonly productsTotalCount = signal(0);
  protected readonly productsLoading = signal(false);
  protected readonly productsError = signal<ApiError | null>(null);
  protected readonly productsTruncated = computed(
    () => this.productsTotalCount() > this.products().length
  );
  protected readonly productMap = computed(() => {
    const mapById = new Map<number, ProductDto>();
    for (const product of this.products()) {
      mapById.set(product.id, product);
    }
    return mapById;
  });

  protected readonly form = new FormGroup({
    reference: new FormControl('', {
      nonNullable: true,
      validators: [optionalTrimmedMaxLengthValidator(100)]
    }),
    lines: new FormArray<FormGroup>([])
  });

  protected readonly lineRows = signal<StockLineRow[]>([]);
  protected readonly selectedProductIds = signal<Record<number, number | null>>({});
  protected readonly isSubmitting = signal(false);
  protected readonly submitError = signal<ApiError | null>(null);
  protected readonly topFieldErrors = signal<Record<string, string[]>>({});
  protected readonly lineFieldErrors = signal<Record<number, Record<string, string[]>>>({});
  protected readonly lastResult = signal<StockDocumentResultDto | null>(null);

  private nextRowId = 1;
  private initializedMode: StockOperationMode | null = null;

  constructor() {
    this.destroyRef.onDestroy(() => this.disposeAllRows());

    // مسح خطأ حقل reference القادم من الخادم عند تغيير المستخدم لقيمته.
    this.form.controls.reference.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.clearTopFieldError('reference'));

    // قراءة الوضع تفاعلياً من route.data لتجديد النموذج والأخطاء عند التبديل بين /stock/receive و /stock/issue.
    this.route.data
      .pipe(
        map((data): StockOperationMode => (data['mode'] === 'issue' ? 'issue' : 'receive')),
        distinctUntilChanged(),
        takeUntilDestroyed()
      )
      .subscribe((nextMode) => {
        if (this.initializedMode !== nextMode) {
          this.initializedMode = nextMode;
          this.mode.set(nextMode);
          this.lastResult.set(null);
          this.resetFormAndErrors();
        }
      });

    this.loadProducts();
  }

  /** يجلب أول 100 منتج لقائمة الاختيار في السطور. */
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

  /** يضيف سطراً جديداً متوافقاً مع الوضع الحالي ويمسح خطأ lines العام. */
  protected addLine(): void {
    if (this.isSubmitting()) {
      return;
    }

    const row = this.createRow(this.mode());
    this.form.controls.lines.push(row.group);
    this.lineRows.update((current) => [...current, row]);
    this.clearTopFieldError('lines');
  }

  /** يحذف سطراً محدداً (يُمنع حذف آخر سطر) ويزيل أخطاءه وبياناته المرتبطة بـ rowId. */
  protected removeLine(rowId: number): void {
    if (this.isSubmitting() || this.lineRows().length <= 1) {
      return;
    }

    const rows = this.lineRows();
    const index = rows.findIndex((r) => r.rowId === rowId);
    if (index === -1) {
      return;
    }

    const target = rows[index];
    target.destroy$.next();
    target.destroy$.complete();

    this.form.controls.lines.removeAt(index);
    this.lineRows.set(rows.filter((r) => r.rowId !== rowId));

    this.selectedProductIds.update((current) => {
      const next = { ...current };
      delete next[rowId];
      return next;
    });
    this.lineFieldErrors.update((current) => {
      const next = { ...current };
      delete next[rowId];
      return next;
    });
  }

  protected selectedProductForRow(rowId: number): ProductDto | null {
    const productId = this.selectedProductIds()[rowId];
    if (!productId) {
      return null;
    }

    return this.productMap().get(productId) ?? null;
  }

  protected qty(value: number): string {
    return formatQuantity(value);
  }

  protected cost(value: number): string {
    return formatCost(value);
  }

  protected referenceMessages(): string[] {
    const local = clientErrorMessage(this.form.controls.reference, this.i18n);
    const server = this.topFieldErrors()['reference'] ?? [];
    return local ? [local, ...server] : server;
  }

  protected linesTopErrors(): string[] {
    return this.topFieldErrors()['lines'] ?? [];
  }

  protected lineMessages(row: StockLineRow, field: LineFieldName): string[] {
    const control = row.group.get(field);
    const local = control ? clientErrorMessage(control, this.i18n) : null;
    const server = this.lineFieldErrors()[row.rowId]?.[field.toLowerCase()] ?? [];
    return local ? [local, ...server] : server;
  }

  protected dismissResult(): void {
    this.lastResult.set(null);
  }

  /** يرسل مستند الاستلام أو الصرف ويمنع الإرسال المزدوج ويحتفظ بالسطور عند 409/400. */
  protected submit(): void {
    if (this.isSubmitting()) {
      return;
    }

    this.form.markAllAsTouched();
    if (this.form.invalid || this.lineRows().length === 0) {
      return;
    }

    this.clearServerErrors();
    this.isSubmitting.set(true);

    // حفظ ترتيب معرّفات السطور وقت الإرسال لربط أخطاء lines[i].field بالسطر الصحيح بدقة.
    const rowsSnapshot = this.lineRows().slice();
    const rowIdsSnapshot = rowsSnapshot.map((r) => r.rowId);
    const trimmedRef = this.form.controls.reference.value.trim();
    const reference = trimmedRef.length > 0 ? trimmedRef : null;

    const request$ = this.isReceive()
      ? this.stockApi.receive({
          reference,
          lines: this.buildReceiveLines(rowsSnapshot)
        })
      : this.stockApi.issue({
          reference,
          lines: this.buildIssueLines(rowsSnapshot)
        });

    request$
      .pipe(
        finalize(() => this.isSubmitting.set(false)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: (result) => this.handleSuccess(result),
        error: (error: unknown) => {
          if (isApiError(error)) {
            this.handleServerError(error, rowIdsSnapshot);
          }
        }
      });
  }

  private buildReceiveLines(rows: StockLineRow[]): ReceiveStockLineRequest[] {
    return rows.map((row) => {
      const productId = Number(row.group.get('productId')?.value);
      const quantity = Number(toPlainDecimalString(row.group.get('quantity')?.value));
      const unitCost = Number(toPlainDecimalString(row.group.get('unitCost')?.value));
      return { productId, quantity, unitCost };
    });
  }

  private buildIssueLines(rows: StockLineRow[]): IssueStockLineRequest[] {
    // في وضع الصرف تُبنى الحمولة بدون unitCost نهائياً.
    return rows.map((row) => {
      const productId = Number(row.group.get('productId')?.value);
      const quantity = Number(toPlainDecimalString(row.group.get('quantity')?.value));
      return { productId, quantity };
    });
  }

  private handleSuccess(result: StockDocumentResultDto): void {
    this.patchLocalProducts(result.updatedProducts);
    this.lastResult.set(result);
    this.resetFormAndErrors();

    const messageKey = this.isReceive() ? 'msgReceiveSaved' : 'msgIssueSaved';
    this.notifications.success(this.i18n.tf(messageKey, result.movements.length));
  }

  private handleServerError(error: ApiError, rowIdsSnapshot: number[]): void {
    this.submitError.set(error);

    const top: Record<string, string[]> = {};
    const refErrors = getExactServerFieldErrors(error, 'reference');
    if (refErrors.length > 0) {
      top['reference'] = refErrors;
    }

    const linesErrors = getExactServerFieldErrors(error, 'lines');
    if (linesErrors.length > 0) {
      top['lines'] = linesErrors;
    }
    this.topFieldErrors.set(top);

    const mappedLines: Record<number, Record<string, string[]>> = {};
    for (const [key, messages] of Object.entries(error.errors)) {
      const parsed = parseLineErrorKey(key);
      if (!parsed) {
        continue;
      }

      const rowId = rowIdsSnapshot[parsed.index];
      if (rowId === undefined) {
        continue;
      }

      const fieldKey = parsed.field.toLowerCase();
      if (!mappedLines[rowId]) {
        mappedLines[rowId] = {};
      }
      mappedLines[rowId][fieldKey] = [...(mappedLines[rowId][fieldKey] ?? []), ...messages];
    }

    this.lineFieldErrors.set(mappedLines);
  }

  /** يحدّث الأرصدة والمتوسطات المحلية مباشرةً من استجابة الخادم دون طلب GET إضافي. */
  private patchLocalProducts(updated: ProductDto[]): void {
    if (updated.length === 0) {
      return;
    }

    const updatesById = new Map(updated.map((p) => [p.id, p]));
    this.products.update((current) => current.map((p) => updatesById.get(p.id) ?? p));
  }

  private resetFormAndErrors(): void {
    this.disposeAllRows();
    this.form.controls.lines.clear();
    this.form.controls.reference.reset('');
    this.selectedProductIds.set({});
    this.clearServerErrors();

    const firstRow = this.createRow(this.mode());
    this.form.controls.lines.push(firstRow.group);
    this.lineRows.set([firstRow]);
  }

  private createRow(mode: StockOperationMode): StockLineRow {
    const rowId = this.nextRowId++;
    const destroy$ = new Subject<void>();

    const controls: Record<string, FormControl<number | null>> = {
      productId: new FormControl<number | null>(null, {
        validators: [Validators.required, positiveNumberValidator()]
      }),
      quantity: new FormControl<number | null>(null, {
        validators: [Validators.required, positiveNumberValidator(), decimalPlacesValidator(3)]
      })
    };

    // حقل unitCost يُضاف فقط في وضع receive ولا وجود له إطلاقاً في وضع issue.
    if (mode === 'receive') {
      controls['unitCost'] = new FormControl<number | null>(null, {
        validators: [Validators.required, positiveNumberValidator(), decimalPlacesValidator(4)]
      });
    }

    const group = new FormGroup(controls);

    group.controls['productId'].valueChanges
      .pipe(takeUntil(destroy$), takeUntilDestroyed(this.destroyRef))
      .subscribe((value) => {
        const numericId = typeof value === 'number' && Number.isFinite(value) && value > 0 ? value : null;
        this.selectedProductIds.update((current) => ({ ...current, [rowId]: numericId }));
        this.clearLineFieldError(rowId, 'productid');
      });

    group.controls['quantity'].valueChanges
      .pipe(takeUntil(destroy$), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.clearLineFieldError(rowId, 'quantity'));

    if (mode === 'receive') {
      group.controls['unitCost'].valueChanges
        .pipe(takeUntil(destroy$), takeUntilDestroyed(this.destroyRef))
        .subscribe(() => this.clearLineFieldError(rowId, 'unitcost'));
    }

    return { rowId, group, destroy$ };
  }

  private clearServerErrors(): void {
    this.submitError.set(null);
    this.topFieldErrors.set({});
    this.lineFieldErrors.set({});
  }

  private clearTopFieldError(field: string): void {
    const current = this.topFieldErrors();
    if (!(field in current)) {
      return;
    }

    const next = { ...current };
    delete next[field];
    this.topFieldErrors.set(next);
  }

  private clearLineFieldError(rowId: number, fieldLower: string): void {
    const currentRowErrors = this.lineFieldErrors()[rowId];
    if (!currentRowErrors || !(fieldLower in currentRowErrors)) {
      return;
    }

    const nextRow = { ...currentRowErrors };
    delete nextRow[fieldLower];
    this.lineFieldErrors.update((current) => ({ ...current, [rowId]: nextRow }));
  }

  private disposeAllRows(): void {
    for (const row of this.lineRows()) {
      row.destroy$.next();
      row.destroy$.complete();
    }
  }
}
