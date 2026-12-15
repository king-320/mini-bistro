import { MenuCategory, MenuItemDto } from './menu.models';

// سطر واحد داخل طلب إنشاء فاتورة (يقتصر على المعرّف والكمية فقط لأن التسعير يتم حصراً على الخادم)
export interface CreateOrderItemRequest {
  menuItemId: number;
  quantity: number;
}

// جسم طلب إنشاء فاتورة جديدة عبر POST /api/orders
export interface CreateOrderRequest {
  items: CreateOrderItemRequest[];
}

// سطر تفصيلي في الفاتورة المرجعة من الخادم (مطابق لسجل OrderItemDto)
export interface OrderItemDto {
  id: number;
  menuItemId: number;
  menuItemName: string;
  category: MenuCategory;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

// الفاتورة الكاملة المرجعة من الخادم (مطابقة لسجل OrderDto)
export interface OrderDto {
  id: number;
  createdAt: string;
  subtotal: number;
  discount: number;
  total: number;
  items: OrderItemDto[];
}

// عنصر داخل سلة الطلبات المحلية في الواجهة قبل الإرسال للخادم
export interface CartItem {
  menuItem: MenuItemDto;
  quantity: number;
}

// نتيجة المعاينة التقديرية للسلة في الواجهة (الاعتماد النهائي دائماً لما يحسبه الخادم)
export interface PricingPreview {
  subtotal: number;
  foodSubtotal: number;
  discount: number;
  total: number;
  discountQualified: boolean;
  amountRemainingForDiscount: number;
}