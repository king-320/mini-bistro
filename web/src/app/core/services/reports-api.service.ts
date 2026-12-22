import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ValuationReportDto } from '../models/valuation.models';

/**
 * خدمة الاتصال بتقارير المخزون في ReportsController (/api/reports/*).
 */
@Injectable({ providedIn: 'root' })
export class ReportsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/api/reports`;

  /** يجلب تقرير تقييم المخزون المالي الكامل (GET /api/reports/valuation). */
  getValuation(): Observable<ValuationReportDto> {
    return this.http.get<ValuationReportDto>(`${this.baseUrl}/valuation`);
  }
}
