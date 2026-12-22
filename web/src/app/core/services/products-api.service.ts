import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { PagedResult } from '../models/api.models';
import {
  CreateProductRequest,
  ProductDto,
  ProductQueryParameters,
  UpdateProductRequest
} from '../models/product.models';
import { StockMovementDto } from '../models/stock.models';

/**
 * خدمة الاتصال بنقاط نهاية المنتجات الست في ProductsController (/api/products).
 * تبقى جميع استدعاءات HttpClient محصورة داخل الخدمات وممنوعة تماماً داخل المكوّنات.
 */
@Injectable({ providedIn: 'root' })
export class ProductsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/api/products`;

  /**
   * يجلب قائمة مرقّمة من المنتجات مع دعم البحث وفلتر المخزون المنخفض.
   * يرسل search فقط إذا كان غير فارغ بعد trim()، ويرسل lowStockOnly فقط عندما يساوي true.
   */
  getPaged(query?: ProductQueryParameters): Observable<PagedResult<ProductDto>> {
    let params = new HttpParams();

    const trimmedSearch = query?.search?.trim();
    if (trimmedSearch) {
      params = params.set('search', trimmedSearch);
    }

    if (query?.lowStockOnly === true) {
      params = params.set('lowStockOnly', 'true');
    }

    if (query?.page !== undefined && query.page !== null) {
      params = params.set('page', String(query.page));
    }

    if (query?.pageSize !== undefined && query.pageSize !== null) {
      params = params.set('pageSize', String(query.pageSize));
    }

    return this.http.get<PagedResult<ProductDto>>(this.baseUrl, { params });
  }

  /** يجلب بيانات منتج واحد حسب معرّفه (GET /api/products/{id}). */
  getById(id: number): Observable<ProductDto> {
    return this.http.get<ProductDto>(`${this.baseUrl}/${id}`);
  }

  /** ينشئ منتجاً جديداً برصيد ومتوسط صفريين على الخادم (POST /api/products). */
  create(request: CreateProductRequest): Observable<ProductDto> {
    return this.http.post<ProductDto>(this.baseUrl, request);
  }

  /** يعدّل الاسم والوحدة وحد إعادة الطلب فقط لمنتج قائم (PUT /api/products/{id}). */
  update(id: number, request: UpdateProductRequest): Observable<ProductDto> {
    return this.http.put<ProductDto>(`${this.baseUrl}/${id}`, request);
  }

  /** يحذف منتجاً قائماً إذا لم تكن له أي حركات مسجّلة (DELETE /api/products/{id}). */
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  /** يجلب سجل حركات منتج معيّن مرقّماً ومن الأحدث إلى الأقدم (GET /api/products/{id}/movements). */
  getMovements(
    productId: number,
    page = 1,
    pageSize = 10
  ): Observable<PagedResult<StockMovementDto>> {
    const params = new HttpParams()
      .set('page', String(page))
      .set('pageSize', String(pageSize));

    return this.http.get<PagedResult<StockMovementDto>>(
      `${this.baseUrl}/${productId}/movements`,
      { params }
    );
  }
}
