// التصنيفات المعتمدة لأصناف القائمة في النظام (مطابقة لتعداد MenuCategory في الباك إند)
export type MenuCategory = 'Food' | 'Drink';

// نموذج استجابة الترقيم العام المطابق لسجل PagedResult<T> في طبقة Application
export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

// نموذج بيانات صنف واحد في القائمة المطابق لسجل MenuItemDto
export interface MenuItemDto {
  id: number;
  name: string;
  category: MenuCategory;
  price: number;
  isAvailable: boolean;
}

// نموذج طلب إنشاء صنف جديد عبر POST /api/menu
export interface CreateMenuItemRequest {
  name: string;
  category: MenuCategory;
  price: number;
  isAvailable: boolean;
}

// نموذج طلب تحديث بيانات صنف موجود عبر PUT /api/menu/{id}
export interface UpdateMenuItemRequest {
  name: string;
  category: MenuCategory;
  price: number;
  isAvailable: boolean;
}

// معاملات البحث والفلترة والترقيم المرسلة إلى GET /api/menu
export interface MenuQueryParams {
  search?: string;
  category?: MenuCategory | '';
  page?: number;
  pageSize?: number;
}