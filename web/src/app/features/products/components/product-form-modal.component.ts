import { Component, DestroyRef, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs';
import { isApiError } from '../../../core/models/api.models';
import { ProductDto } from '../../../core/models/product.models';
import { I18nService } from '../../../core/services/i18n.service';
import { ProductsApiService } from '../../../core/services/products-api.service';
import { ServerErrorState, fieldMessages } from '../../../core/validators/form-errors.util';
import {
  decimalPlacesValidator,
  nonBlankMaxLengthValidator,
  nonNegativeNumberValidator
} from '../../../core/validators/stock.validators';
import { FieldErrorsComponent } from '../../../shared/ui/field-errors.component';
import { ModalShellComponent } from '../../../shared/ui/modal-shell.component';

/**
 * نافذة إضافة/تعديل منتج (Reactive Form) بوضعين:
 * - create: code و name و unit و reorderLevel (بدون الرصيد والمتوسط لأنهما يبدآن بصفر على الخادم).
 * - edit: الكود للعرض فقط ولا يُرسل داخل UpdateProductRequest (حماية من Over-posting).
 * تمنع الإرسال المزدوج عبر isSubmitting، وتعرض أخطاء الخادم (400/409) تحت الحقول وفي شريط عام.
 */
@Component({
  selector: 'app-product-form-modal',
  imports: [ReactiveFormsModule, ModalShellComponent, FieldErrorsComponent],
  templateUrl: './product-form-modal.component.html'
})
export class ProductFormModalComponent implements OnInit {
  protected readonly i18n = inject(I18nService);
  private readonly productsApi = inject(ProductsApiService);
  private readonly destroyRef = inject(DestroyRef);

  /** وضع النافذة: إنشاء أو تعديل. */
  readonly mode = input.required<'create' | 'edit'>();

  /** المنتج المراد تعديله (مطلوب في وضع edit فقط). */
  readonly product = input<ProductDto | null>(null);

  /** يُطلق بعد نجاح الحفظ ومعه المنتج المعاد من الخادم. */
  readonly saved = output<ProductDto>();

  /** يُطلق عند إغلاق النافذة (إلغاء/Esc/الخلفية). */
  readonly closed = output<void>();

  protected readonly isSubmitting = signal(false);
  protected readonly server = new ServerErrorState(['code', 'name', 'unit', 'reorderLevel']);

  protected readonly form = new FormGroup({
    code: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, nonBlankMaxLengthValidator(50)]
    }),
    name: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, nonBlankMaxLengthValidator(150)]
    }),
    unit: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, nonBlankMaxLengthValidator(30)]
    }),
    reorderLevel: new FormControl<number | null>(0, {
      validators: [Validators.required, nonNegativeNumberValidator(), decimalPlacesValidator(3)]
    })
  });

  protected readonly title = computed(() =>
    this.mode() === 'edit'
      ? this.i18n.tf('productEditTitle', this.product()?.code ?? '')
      : this.i18n.t('productCreateTitle')
  );

  constructor() {
    // مسح رسالة الخادم الخاصة بالحقل تلقائياً عند تعديل المستخدم لقيمته.
    this.form.controls.code.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.server.clearField('code'));
    this.form.controls.name.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.server.clearField('name'));
    this.form.controls.unit.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.server.clearField('unit'));
    this.form.controls.reorderLevel.valueChanges
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.server.clearField('reorderLevel'));
  }

  ngOnInit(): void {
    const product = this.product();
    if (this.mode() === 'edit' && product) {
      this.form.patchValue({
        code: product.code,
        name: product.name,
        unit: product.unit,
        reorderLevel: product.reorderLevel
      });
      // الكود للعرض فقط في وضع التعديل ولا يُرسل في الطلب.
      this.form.controls.code.disable();
    }
  }

  /** رسائل الحقل: خطأ التحقق المحلي + رسائل الخادم الخاصة به. */
  protected messages(field: 'code' | 'name' | 'unit' | 'reorderLevel'): string[] {
    return fieldMessages(this.form.controls[field], this.server.messagesFor(field), this.i18n);
  }

  /** يرسل الطلب بعد التحقق ويمنع الإرسال المزدوج. */
  protected submit(): void {
    if (this.isSubmitting()) {
      return;
    }

    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }

    this.server.clear();
    this.isSubmitting.set(true);

    const raw = this.form.getRawValue();
    const name = raw.name.trim();
    const unit = raw.unit.trim();
    const reorderLevel = Number(raw.reorderLevel);
    const product = this.product();

    const request$ =
      this.mode() === 'edit' && product
        ? this.productsApi.update(product.id, { name, unit, reorderLevel })
        : this.productsApi.create({
            code: raw.code.trim().toUpperCase(),
            name,
            unit,
            reorderLevel
          });

    request$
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
