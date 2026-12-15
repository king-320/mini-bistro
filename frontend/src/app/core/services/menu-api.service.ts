import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateMenuItemRequest,
  MenuItemDto,
  MenuQueryParams,
  PagedResult,
  UpdateMenuItemRequest,
} from '../models/menu.models';

// خدمة مسؤولة عن جميع طلبات HTTP المتعلقة بإدارة وعرض قائمة الطعام
@Injectable({ providedIn: 'root' })
export class MenuApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/menu`;

  // جلب قائمة الأصناف مع البحث والتصفية حسب التصنيف والترقيم
  getMenu(query: MenuQueryParams = {}): Observable<PagedResult<MenuItemDto>> {
    let params = new HttpParams();

    if (query.search && query.search.trim().length > 0) {
      params = params.set('search', query.search.trim());
    }

    if (query.category) {
      params = params.set('category', query.category);
    }

    if (query.page !== undefined) {
      params = params.set('page', query.page.toString());
    }

    if (query.pageSize !== undefined) {
      params = params.set('pageSize', query.pageSize.toString());
    }

    return this.http.get<PagedResult<MenuItemDto>>(this.baseUrl, { params });
  }

  // جلب تفاصيل صنف واحد بواسطة معرّفه
  getById(id: number): Observable<MenuItemDto> {
    return this.http.get<MenuItemDto>(`${this.baseUrl}/${id}`);
  }

  // إنشاء صنف جديد وإرجاع بياناته بعد الحفظ (201 Created)
  create(request: CreateMenuItemRequest): Observable<MenuItemDto> {
    return this.http.post<MenuItemDto>(this.baseUrl, request);
  }

  // تحديث بيانات صنف موجود وإرجاع بياناته بعد التعديل (200 OK)
  update(id: number, request: UpdateMenuItemRequest): Observable<MenuItemDto> {
    return this.http.put<MenuItemDto>(`${this.baseUrl}/${id}`, request);
  }

  // حذف صنف من القائمة (204 No Content أو 409 Conflict إذا كان مستخدماً في طلب سابق)
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}