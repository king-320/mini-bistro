import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { OrderDto } from '../../core/models/order.models';
import { I18nService } from '../../core/services/i18n.service';
import { OrdersApiService } from '../../core/services/orders-api.service';
import { extractApiErrorMessage } from '../../core/utils/api-error.util';

// شاشة عرض سجل الطلبات والفواتير السابقة بدعم كامل للغتين العربية والإنجليزية
@Component({
  selector: 'app-orders-page',
  imports: [DecimalPipe, DatePipe, RouterLink],
  templateUrl: './orders-page.component.html',
  styleUrl: './orders-page.component.css',
})
export class OrdersPageComponent implements OnInit {
  private readonly ordersApi = inject(OrdersApiService);
  readonly i18n = inject(I18nService);

  readonly orders = signal<OrderDto[]>([]);
  readonly isLoading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly totalRevenue = computed(() =>
    this.orders().reduce((sum, o) => sum + o.total, 0)
  );

  readonly totalDiscounts = computed(() =>
    this.orders().reduce((sum, o) => sum + o.discount, 0)
  );

  ngOnInit(): void {
    this.loadOrders();
  }

  loadOrders(): void {
    this.isLoading.set(true);
    this.errorMessage.set(null);

    this.ordersApi.getOrders().subscribe({
      next: (data) => {
        this.orders.set(data);
        this.isLoading.set(false);
      },
      error: (err) => {
        this.errorMessage.set(
          extractApiErrorMessage(err, this.i18n.t('error.loadOrders'), this.i18n.lang())
        );
        this.isLoading.set(false);
      },
    });
  }
}