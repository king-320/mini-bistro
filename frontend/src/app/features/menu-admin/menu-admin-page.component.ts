import { DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  CreateMenuItemRequest,
  MenuCategory,
  MenuItemDto,
  UpdateMenuItemRequest,
} from '../../core/models/menu.models';
import { I18nService } from '../../core/services/i18n.service';
import { MenuApiService } from '../../core/services/menu-api.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import { PaginationComponent } from '../../shared/components/pagination/pagination.component';

// شاشة إدارة القائمة (إضافة، تعديل، تعطيل، حذف) بدعم كامل للغتين العربية والإنجليزية
@Component({
  selector: 'app-menu-admin-page',
  imports: [DecimalPipe, FormsModule, PaginationComponent],
  templateUrl: './menu-admin-page.component.html',
  styleUrl: './menu-admin-page.component.css',
})
export class MenuAdminPageComponent implements OnInit {
  private readonly menuApi = inject(MenuApiService);
  readonly i18n = inject(I18nService);

  readonly items = signal<MenuItemDto[]>([]);
  readonly totalCount = signal(0);
  readonly page = signal(1);
  readonly pageSize = signal(10);
  readonly search = signal('');
  readonly categoryFilter = signal<MenuCategory | ''>('');
  readonly isLoading = signal(false);

  readonly errorMessage = signal<string | null>(null);
  readonly successMessage = signal<string | null>(null);

  readonly editingId = signal<number | null>(null);
  readonly formName = signal('');
  readonly formCategory = signal<MenuCategory>('Food');
  readonly formPrice = signal<string>('');
  readonly formIsAvailable = signal(true);
  readonly isSaving = signal(false);

  readonly confirmingDeleteId = signal<number | null>(null);
  readonly deletingId = signal<number | null>(null);

  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.totalCount() / this.pageSize()))
  );

  ngOnInit(): void {
    this.loadMenu();
  }

  loadMenu(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.menuApi
      .getMenu({
        search: this.search(),
        category: this.categoryFilter(),
        page: this.page(),
        pageSize: this.pageSize(),
      })
      .subscribe({
        next: (result) => {
          this.items.set(result.items);
          this.totalCount.set(result.totalCount);
          this.page.set(result.page);
          this.isLoading.set(false);
        },
        error: (err) => {
          this.errorMessage.set(
            extractApiErrorMessage(err, this.i18n.t('error.loadMenu'), this.i18n.lang())
          );
          this.isLoading.set(false);
        },
      });
  }

  applyFilters(): void {
    this.page.set(1);
    this.loadMenu();
  }

  onCategoryFilterChange(value: string): void {
    this.categoryFilter.set(value === 'Food' || value === 'Drink' ? value : '');
    this.page.set(1);
    this.loadMenu();
  }

  onFormCategoryChange(value: string): void {
    this.formCategory.set(value === 'Drink' ? 'Drink' : 'Food');
  }

  goToPage(targetPage: number): void {
    if (targetPage < 1 || targetPage > this.totalPages() || targetPage === this.page()) {
      return;
    }
    this.page.set(targetPage);
    this.loadMenu();
  }

  startEdit(item: MenuItemDto): void {
    this.editingId.set(item.id);
    this.formName.set(item.name);
    this.formCategory.set(item.category);
    this.formPrice.set(item.price.toString());
    this.formIsAvailable.set(item.isAvailable);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.confirmingDeleteId.set(null);
  }

  resetForm(): void {
    this.editingId.set(null);
    this.formName.set('');
    this.formCategory.set('Food');
    this.formPrice.set('');
    this.formIsAvailable.set(true);
  }

  saveItem(): void {
    if (this.isSaving()) {
      return;
    }

    const trimmedName = this.formName().trim();
    const numericPrice = Number(this.formPrice());

    if (!trimmedName) {
      this.errorMessage.set(this.i18n.t('error.nameRequired'));
      return;
    }

    if (!Number.isFinite(numericPrice) || numericPrice <= 0) {
      this.errorMessage.set(this.i18n.t('error.pricePositive'));
      return;
    }

    this.isSaving.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    const currentEditId = this.editingId();
    if (currentEditId === null) {
      const request: CreateMenuItemRequest = {
        name: trimmedName,
        category: this.formCategory(),
        price: numericPrice,
        isAvailable: this.formIsAvailable(),
      };

      this.menuApi.create(request).subscribe({
        next: (created) => {
          this.successMessage.set(
            this.i18n.t('admin.msgCreated', { name: created.name, id: created.id })
          );
          this.resetForm();
          this.isSaving.set(false);
          this.loadMenu();
        },
        error: (err) => {
          this.errorMessage.set(
            extractApiErrorMessage(err, this.i18n.t('error.createItem'), this.i18n.lang())
          );
          this.isSaving.set(false);
        },
      });
    } else {
      const request: UpdateMenuItemRequest = {
        name: trimmedName,
        category: this.formCategory(),
        price: numericPrice,
        isAvailable: this.formIsAvailable(),
      };

      this.menuApi.update(currentEditId, request).subscribe({
        next: (updated) => {
          this.successMessage.set(
            this.i18n.t('admin.msgUpdated', { name: updated.name, id: updated.id })
          );
          this.resetForm();
          this.isSaving.set(false);
          this.loadMenu();
        },
        error: (err) => {
          this.errorMessage.set(
            extractApiErrorMessage(err, this.i18n.t('error.updateItem'), this.i18n.lang())
          );
          this.isSaving.set(false);
        },
      });
    }
  }

  toggleAvailability(item: MenuItemDto): void {
    this.errorMessage.set(null);
    this.successMessage.set(null);

    const request: UpdateMenuItemRequest = {
      name: item.name,
      category: item.category,
      price: item.price,
      isAvailable: !item.isAvailable,
    };

    this.menuApi.update(item.id, request).subscribe({
      next: (updated) => {
        const statusText = updated.isAvailable
          ? this.i18n.t('common.available')
          : this.i18n.t('common.unavailable');
        this.successMessage.set(
          this.i18n.t('admin.msgAvailability', { name: updated.name, status: statusText })
        );
        this.loadMenu();
      },
      error: (err) => {
        this.errorMessage.set(
          extractApiErrorMessage(err, this.i18n.t('error.updateItem'), this.i18n.lang())
        );
      },
    });
  }

  confirmDelete(item: MenuItemDto): void {
    this.deletingId.set(item.id);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    this.menuApi.delete(item.id).subscribe({
      next: () => {
        this.successMessage.set(
          this.i18n.t('admin.msgDeleted', { name: item.name, id: item.id })
        );
        if (this.editingId() === item.id) {
          this.resetForm();
        }
        this.confirmingDeleteId.set(null);
        this.deletingId.set(null);
        this.loadMenu();
      },
      error: (err) => {
        this.errorMessage.set(
          extractApiErrorMessage(err, this.i18n.t('error.deleteItem'), this.i18n.lang())
        );
        this.confirmingDeleteId.set(null);
        this.deletingId.set(null);
      },
    });
  }
}