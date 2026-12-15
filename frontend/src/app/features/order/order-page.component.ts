import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { MenuCategory, MenuItemDto } from '../../core/models/menu.models';
import { CartItem, OrderDto } from '../../core/models/order.models';
import { I18nService } from '../../core/services/i18n.service';
import { MenuApiService } from '../../core/services/menu-api.service';
import { OrdersApiService } from '../../core/services/orders-api.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';
import {
  calculatePricingPreview,
  DISCOUNT_THRESHOLD,
  MAX_DISCOUNT_CAP,
} from '../../core/utils/pricing.util';
import { PaginationComponent } from '../../shared/components/pagination/pagination.component';

// شاشة عرض القائمة وتكوين سلة الطلب وإرسال الطلب للخادم بدعم كامل للعربية والإنجليزية
@Component({
  selector: 'app-order-page',
  imports: [DecimalPipe, DatePipe, FormsModule, RouterLink, PaginationComponent],
  templateUrl: './order-page.component.html',
  styleUrl: './order-page.component.css',
})
export class OrderPageComponent implements OnInit {
  private readonly menuApi = inject(MenuApiService);
  private readonly ordersApi = inject(OrdersApiService);
  readonly i18n = inject(I18nService);

  readonly discountThreshold = DISCOUNT_THRESHOLD;
  readonly maxDiscountCap = MAX_DISCOUNT_CAP;

  readonly items = signal<MenuItemDto[]>([]);
  readonly totalCount = signal(0);
  readonly page = signal(1);
  readonly pageSize = signal(6);
  readonly search = signal('');
  readonly category = signal<MenuCategory | ''>('');
  readonly isLoadingMenu = signal(false);
  readonly menuError = signal<string | null>(null);

  readonly cart = signal<CartItem[]>([]);
  readonly isSubmittingOrder = signal(false);
  readonly orderError = signal<string | null>(null);
  readonly lastCreatedOrder = signal<OrderDto | null>(null);

  readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.totalCount() / this.pageSize()))
  );

  readonly cartItemCount = computed(() =>
    this.cart().reduce((sum, entry) => sum + entry.quantity, 0)
  );

  readonly pricing = computed(() => calculatePricingPreview(this.cart()));

  ngOnInit(): void {
    this.loadMenu();
  }

  loadMenu(): void {
    this.isLoadingMenu.set(true);
    this.menuError.set(null);

    this.menuApi
      .getMenu({
        search: this.search(),
        category: this.category(),
        page: this.page(),
        pageSize: this.pageSize(),
      })
      .subscribe({
        next: (result) => {
          this.items.set(result.items);
          this.totalCount.set(result.totalCount);
          this.page.set(result.page);
          this.isLoadingMenu.set(false);
        },
        error: (err) => {
          this.menuError.set(
            extractApiErrorMessage(err, this.i18n.t('error.loadMenu'), this.i18n.lang())
          );
          this.isLoadingMenu.set(false);
        },
      });
  }

  applyFilters(): void {
    this.page.set(1);
    this.loadMenu();
  }

  setCategory(value: MenuCategory | ''): void {
    this.category.set(value);
    this.page.set(1);
    this.loadMenu();
  }

  onPageSizeChange(value: number | string): void {
    const parsed = Number(value);
    if (parsed > 0) {
      this.pageSize.set(parsed);
      this.page.set(1);
      this.loadMenu();
    }
  }

  goToPage(targetPage: number): void {
    if (targetPage < 1 || targetPage > this.totalPages() || targetPage === this.page()) {
      return;
    }
    this.page.set(targetPage);
    this.loadMenu();
  }

  getCartQuantity(menuItemId: number): number {
    const existing = this.cart().find((c) => c.menuItem.id === menuItemId);
    return existing ? existing.quantity : 0;
  }

  addToCart(item: MenuItemDto): void {
    if (!item.isAvailable) {
      return;
    }

    this.orderError.set(null);
    this.cart.update((current) => {
      const existingIndex = current.findIndex((c) => c.menuItem.id === item.id);
      if (existingIndex === -1) {
        return [...current, { menuItem: item, quantity: 1 }];
      }

      return current.map((entry, idx) =>
        idx === existingIndex
          ? { ...entry, quantity: Math.min(entry.quantity + 1, 100) }
          : entry
      );
    });
  }

  updateQuantity(menuItemId: number, delta: number): void {
    this.orderError.set(null);
    this.cart.update((current) =>
      current
        .map((entry) =>
          entry.menuItem.id === menuItemId
            ? { ...entry, quantity: Math.min(entry.quantity + delta, 100) }
            : entry
        )
        .filter((entry) => entry.quantity > 0)
    );
  }

  removeFromCart(menuItemId: number): void {
    this.cart.update((current) =>
      current.filter((entry) => entry.menuItem.id !== menuItemId)
    );
  }

  clearCart(): void {
    this.cart.set([]);
    this.orderError.set(null);
  }

  placeOrder(): void {
    const currentCart = this.cart();
    if (currentCart.length === 0 || this.isSubmittingOrder()) {
      return;
    }

    this.isSubmittingOrder.set(true);
    this.orderError.set(null);

    const request = {
      items: currentCart.map((entry) => ({
        menuItemId: entry.menuItem.id,
        quantity: entry.quantity,
      })),
    };

    this.ordersApi.createOrder(request).subscribe({
      next: (createdOrder) => {
        this.lastCreatedOrder.set(createdOrder);
        this.cart.set([]);
        this.isSubmittingOrder.set(false);
      },
      error: (err) => {
        this.orderError.set(
          extractApiErrorMessage(err, this.i18n.t('error.placeOrder'), this.i18n.lang())
        );
        this.isSubmittingOrder.set(false);
      },
    });
  }
}