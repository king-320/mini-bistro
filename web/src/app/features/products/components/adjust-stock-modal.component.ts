import { Component, DestroyRef, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { isApiError } from '../../../core/models/api.models';
import { ProductDto } from '../../../core/models/product.models';
import { StockAdjustResultDto } from '../../../core/models/stock.models';
import { I18nService } from '../../../core/services/i18n.service';
import { StockApiService } from '../../../core/services/stock-api.service';
import { formatCost, formatQuantity, formatSignedQuantity, roundQuantityForDisplay, toPlainDecimalString } from '../../../core/utils/decimal.util';
import { ServerErrorState, fieldMessages } from '../../../core/validators/form-errors.util';
import {
  decimalPlacesValidator,
  nonBlankMaxLengthValidator,
  nonNegativeNumberValidator
} from '../../../core/validators/stock.validators';
import { FieldErrorsComponent } from '../../../shared/ui/field-errors.component';
import { ModalShellComponent } from '../../../shared/ui/modal-shell.component';

/** نتيجة المعاينة الحية لفرق الجرد. */
interface DiffPreview {
  value: number;
  kind: 'surplus' | 'shortage' | 'none';
}

/**
 * نافذة الجرد الفعلي (Adjust) وفق الافتراض 11:
 * - countedQuantity يبدأ بـ null (وليس 0) كي لا يُصفَّر الرصيد بالخطأ.
 * - معاينة حية للفرق (فائض/عجز/لا فرق) دون منع الإرسال عند الفرق الصفري:
 *   يبقى الخادم مصدر الحقيقة فتظهر رسالة 400 الحقيقية تحت countedQuantity.
 */
@Component({
  selector: 'app-adjust-stock-modal',
  imports: [ReactiveFormsModule, ModalShellComponent, FieldErrorsComponent],
  templateUrl: './adjust-stock-modal.component.html'
})
export class AdjustStockModalComponent {
  protected readonly i18n = inject(I18nService);
  private readonly stockApi = inject(StockApiService);
  private readonly destroyRef = inject(DestroyRef);

  /** المنتج المراد جرده. */
  readonly product = input.required<ProductDto>();

  /** يُطلق بعد نجاح التسوية. */
  readonly saved = output<StockAdjustResultDto>();

  /** يُطلق عند إغلاق النافذة. */
  readonly closed = output<void>();

  protected readonly isSubmitting = signal(false);
  protected readonly server = new ServerErrorState(['countedQuantity', 'reason']);

  protected readonly form = new FormGroup({
    countedQuantity: new FormControl<number | null>(null, {
      validators: [Validators.required, nonNegativeNumberValidator(), decimalPlacesValidator(3)]
    }),
    reason: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, nonBlankMaxLengthValidator(250)]
    })
  });

  private readonly countedValue = toSignal(this.form.controls.countedQuantity.valueChanges, {
    initialValue: this.form.controls.countedQuantity.value
  });

  protected readonly title = computed(() => this.i18n.tf('adjustTitle', this.product().code));

  /** الفرق = المجرود - المسجّل؛ يُحسب فقط لقيمة رقمية صالحة غير سالبة (null/''/undefined لا تُحوَّل إلى 0). */
  protected readonly diff = computed<DiffPreview | null>(() => {
    const counted: unknown = this.countedValue();
    if (counted === null || counted === undefined || (typeof counted === 'string' && counted.trim() === '')) {
      return null;
    }

    const plain = toPlainDecimalString(counted);
    if (plain === null) {
      return null;
    }

    const countedNumber = Number(plain);
    if (!Number.isFinite(countedNumber) || countedNumber < 0) {
      return null;
    }

    const value = roundQuantityForDisplay(countedNumber - this.product().quantityOnHand);
    return { value, kind: value > 0 ? 'surplus' : value < 0 ? 'shortage' : 'none' };
  });

  constructor() {
    this.form.controls.countedQuantity.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.server.clearField('countedQuantity'));
    this.form.controls.reason.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.server.clearField('reason'));
  }

  protected messages(field: 'countedQuantity' | 'reason'): string[] {
    return fieldMessages(this.form.controls[field], this.server.messagesFor(field), this.i18n);
  }

  protected qty(value: number): string {
    return formatQuantity(value);
  }

  protected cost(value: number): string {
    return formatCost(value);
  }

  protected signed(value: number): string {
    return formatSignedQuantity(value);
  }

  /** يرسل التسوية بعد التحقق المحلي (الفرق الصفري لا يُمنع محلياً) ويمنع الإرسال المزدوج. */
  protected submit(): void {
    if (this.isSubmitting()) {
      return;
    }

    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }

    const plain = toPlainDecimalString(this.form.controls.countedQuantity.value);
    if (plain === null) {
      return;
    }

    this.server.clear();
    this.isSubmitting.set(true);

    this.stockApi
      .adjust({
        productId: this.product().id,
        countedQuantity: Number(plain),
        reason: this.form.controls.reason.value.trim()
      })
      .pipe(
        finalize(() => this.isSubmitting.set(false)),
        takeUntilDestroyed(this.destroyRef)
      )
      .subscribe({
        next: (result) => this.saved.emit(result),
        error: (error: unknown) => {
          if (isApiError(error)) {
            this.server.set(error);
          }
        }
      });
  }
}
