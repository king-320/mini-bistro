import { ProductDto } from './product.models';

/**
 * أنواع حركات المخزون الرسمية المطابقة لـ MovementType في الخادم.
 */
export type MovementType = 'Receive' | 'Issue' | 'Adjust';

/**
 * سطر واحد داخل مستند استلام المشتريات (POST /api/stock/receive).
 */
export interface ReceiveStockLineRequest {
  productId: number;
  quantity: number;
  unitCost: number;
}

/**
 * طلب تنفيذ مستند استلام مشتريات كامل بنمط الكل أو لا شيء.
 */
export interface ReceiveStockRequest {
  reference?: string | null;
  lines: ReceiveStockLineRequest[];
}

/**
 * سطر واحد داخل مستند صرف للمطبخ (POST /api/stock/issue).
 * لا يحتوي على unitCost لأن الصرف يتم دائماً بمتوسط التكلفة المحسوب على الخادم فقط.
 */
export interface IssueStockLineRequest {
  productId: number;
  quantity: number;
}

/**
 * طلب تنفيذ مستند صرف مخزون للمطبخ كامل بنمط الكل أو لا شيء.
 */
export interface IssueStockRequest {
  reference?: string | null;
  lines: IssueStockLineRequest[];
}

/**
 * طلب تنفيذ تسوية جرد فعلي لمنتج واحد (POST /api/stock/adjust).
 */
export interface AdjustStockRequest {
  productId: number;
  countedQuantity: number;
  reason: string;
}

/**
 * سجل حركة مخزنية واحدة كما يُعاد من الخادم.
 */
export interface StockMovementDto {
  id: number;
  productId: number;
  productCode: string;
  productName: string;
  type: MovementType;
  quantity: number;
  unitCost: number;
  reference: string | null;
  reason: string | null;
  createdAt: string;
}

/**
 * نتيجة تنفيذ مستند استلام أو صرف كامل (POST /api/stock/receive أو issue).
 */
export interface StockDocumentResultDto {
  operation: MovementType;
  reference: string | null;
  movements: StockMovementDto[];
  updatedProducts: ProductDto[];
}

/**
 * نتيجة تنفيذ تسوية جرد فعلي لمنتج واحد (POST /api/stock/adjust).
 */
export interface StockAdjustResultDto {
  product: ProductDto;
  movement: StockMovementDto;
}
