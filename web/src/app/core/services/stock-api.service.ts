import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AdjustStockRequest,
  IssueStockRequest,
  ReceiveStockRequest,
  StockAdjustResultDto,
  StockDocumentResultDto
} from '../models/stock.models';

/**
 * خدمة الاتصال بعمليات المخزون الثلاث في StockController (/api/stock/*).
 */
@Injectable({ providedIn: 'root' })
export class StockApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/api/stock`;

  /** يسجّل مستند استلام مشتريات كامل ويُحدّث متوسط التكلفة المرجّح (POST /api/stock/receive). */
  receive(request: ReceiveStockRequest): Observable<StockDocumentResultDto> {
    return this.http.post<StockDocumentResultDto>(`${this.baseUrl}/receive`, request);
  }

  /** يسجّل مستند صرف للمطبخ بالمتوسط الحالي بنمط الكل أو لا شيء (POST /api/stock/issue). */
  issue(request: IssueStockRequest): Observable<StockDocumentResultDto> {
    return this.http.post<StockDocumentResultDto>(`${this.baseUrl}/issue`, request);
  }

  /** ينفّذ تسوية جرد فعلي لمنتج واحد مع تسجيل حركة الفرق (POST /api/stock/adjust). */
  adjust(request: AdjustStockRequest): Observable<StockAdjustResultDto> {
    return this.http.post<StockAdjustResultDto>(`${this.baseUrl}/adjust`, request);
  }
}
