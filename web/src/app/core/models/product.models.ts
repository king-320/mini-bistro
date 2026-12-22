/**
 * نموذج بيانات المنتج المُعاد من نقاط نهاية /api/products.
 * يطابق ProductDto في الواجهة الخلفية (يشمل isLowStock المشتق، ويُخفي version الداخلي).
 */
export interface ProductDto {
  id: number;
  code: string;
  name: string;
  unit: string;
  reorderLevel: number;
  quantityOnHand: number;
  averageCost: number;
  isLowStock: boolean;
}

/**
 * معاملات الاستعلام والبحث والترقيم لطلب GET /api/products.
 */
export interface ProductQueryParameters {
  search?: string;
  lowStockOnly?: boolean;
  page?: number;
  pageSize?: number;
}

/**
 * طلب إنشاء منتج جديد (POST /api/products).
 * لا يشمل quantityOnHand أو averageCost لأن الرصيد والمتوسط يبدآن بـ 0 على الخادم فقط.
 */
export interface CreateProductRequest {
  code: string;
  name: string;
  unit: string;
  reorderLevel: number;
}

/**
 * طلب تعديل منتج قائم (PUT /api/products/{id}).
 * يقتصر على الاسم والوحدة وحد إعادة الطلب لحماية الكود والرصيد والمتوسط من Over-posting.
 */
export interface UpdateProductRequest {
  name: string;
  unit: string;
  reorderLevel: number;
}
