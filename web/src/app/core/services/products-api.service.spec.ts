import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { environment } from '../../../environments/environment';
import { apiErrorInterceptor } from '../http/api-error.interceptor';
import { ApiError, PagedResult } from '../models/api.models';
import { ProductDto } from '../models/product.models';
import { StockMovementDto } from '../models/stock.models';
import { ProductsApiService } from './products-api.service';

/**
 * اختبارات وحدة لخدمة ProductsApiService مع التحقق من عمل apiErrorInterceptor.
 */
describe('ProductsApiService', () => {
  let service: ProductsApiService;
  let httpMock: HttpTestingController;
  const productsUrl = `${environment.apiBaseUrl}/api/products`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiErrorInterceptor])),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(ProductsApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('لا يرسل search الفارغ أو المسافات ولا يرسل lowStockOnly عند false أو الغياب', () => {
    const emptyPage: PagedResult<ProductDto> = {
      items: [],
      totalCount: 0,
      page: 1,
      pageSize: 10
    };

    service.getPaged({ search: '   ', lowStockOnly: false }).subscribe((res) => {
      expect(res).toEqual(emptyPage);
    });

    const req1 = httpMock.expectOne((r) => r.url === productsUrl);
    expect(req1.request.method).toBe('GET');
    expect(req1.request.params.has('search')).toBe(false);
    expect(req1.request.params.has('lowStockOnly')).toBe(false);
    req1.flush(emptyPage);

    service.getPaged({}).subscribe();
    const req2 = httpMock.expectOne((r) => r.url === productsUrl);
    expect(req2.request.params.has('search')).toBe(false);
    expect(req2.request.params.has('lowStockOnly')).toBe(false);
    req2.flush(emptyPage);
  });

  it('يرسل search بعد trim() مع lowStockOnly=true ومعاملات الترقيم', () => {
    service
      .getPaged({ search: '  OIL-001  ', lowStockOnly: true, page: 2, pageSize: 25 })
      .subscribe();

    const req = httpMock.expectOne((r) => r.url === productsUrl);
    expect(req.request.params.get('search')).toBe('OIL-001');
    expect(req.request.params.get('lowStockOnly')).toBe('true');
    expect(req.request.params.get('page')).toBe('2');
    expect(req.request.params.get('pageSize')).toBe('25');
    req.flush({ items: [], totalCount: 0, page: 2, pageSize: 25 });
  });

  it('يطلب سجل حركات المنتج بمساره ومعاملات الترقيم الصحيحة', () => {
    const mockResult: PagedResult<StockMovementDto> = {
      items: [],
      totalCount: 0,
      page: 3,
      pageSize: 20
    };

    service.getMovements(7, 3, 20).subscribe((res) => {
      expect(res).toEqual(mockResult);
    });

    const req = httpMock.expectOne((r) => r.url === `${productsUrl}/7/movements`);
    expect(req.request.method).toBe('GET');
    expect(req.request.params.get('page')).toBe('3');
    expect(req.request.params.get('pageSize')).toBe('20');
    req.flush(mockResult);
  });

  it('يطبّع استجابة 404 ProblemDetails عبر apiErrorInterceptor إلى ApiError', () => {
    let caughtError: ApiError | undefined;

    service.getById(99999).subscribe({
      next: () => {
        throw new Error('كان متوقعاً فشل الطلب برمز 404.');
      },
      error: (err: ApiError) => {
        caughtError = err;
      }
    });

    const req = httpMock.expectOne(`${productsUrl}/99999`);
    req.flush(
      {
        title: 'Not Found',
        status: 404,
        detail: 'Product with id 99999 was not found.',
        traceId: 'trace-404-test'
      },
      { status: 404, statusText: 'Not Found' }
    );

    expect(caughtError).toEqual({
      status: 404,
      title: 'Not Found',
      message: 'Product with id 99999 was not found.',
      errors: {},
      traceId: 'trace-404-test',
      isNetworkError: false
    });
  });
});
