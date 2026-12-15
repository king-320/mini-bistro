import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreateOrderRequest, OrderDto } from '../models/order.models';

// خدمة مسؤولة عن إنشاء الطلبات واستعراض سجل الفواتير السابقة
@Injectable({ providedIn: 'root' })
export class OrdersApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/orders`;

  // إرسال طلب جديد للخادم لحساب الأسعار والخصم وحفظ الفاتورة (201 Created)
  createOrder(request: CreateOrderRequest): Observable<OrderDto> {
    return this.http.post<OrderDto>(this.baseUrl, request);
  }

  // جلب جميع الطلبات السابقة مرتبة من الأحدث إلى الأقدم مع تفاصيل الأصناف
  getOrders(): Observable<OrderDto[]> {
    return this.http.get<OrderDto[]>(this.baseUrl);
  }
}