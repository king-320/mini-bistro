import { ApiError } from '../models/api.models';
import {
  ServerErrorState,
  getExactServerFieldErrors,
  getServerFieldErrors,
  parseLineErrorKey
} from './form-errors.util';

/**
 * اختبارات وحدة لأدوات ربط أخطاء الخادم بالحقول العلوية وبسطور المستندات.
 */
describe('form-errors.util', () => {
  const sampleError: ApiError = {
    status: 400,
    title: 'Validation failed',
    message: 'One or more validation errors occurred.',
    errors: {
      Reference: ['Reference is too long.'],
      'lines[0].quantity': ['Quantity must be greater than zero.'],
      'lines[1].productId': ['Product not found.'],
      Code: ['Code is required.']
    },
    isNetworkError: false
  };

  describe('parseLineErrorKey', () => {
    it('يحلّل مفاتيح أخطاء السطور إلى index و field بغض النظر عن حالة الأحرف أو المسافات', () => {
      expect(parseLineErrorKey('lines[0].quantity')).toEqual({ index: 0, field: 'quantity' });
      expect(parseLineErrorKey('  LINES[2].unitCost  ')).toEqual({ index: 2, field: 'unitCost' });
    });

    it('يعيد null للمفاتيح التي لا تمثّل سطراً صالحاً', () => {
      expect(parseLineErrorKey('reference')).toBeNull();
      expect(parseLineErrorKey('lines[-1].quantity')).toBeNull();
      expect(parseLineErrorKey('lines[0].')).toBeNull();
      expect(parseLineErrorKey('items[0].quantity')).toBeNull();
    });
  });

  describe('getServerFieldErrors', () => {
    it('يطابق المفاتيح بشكل غير حساس لحالة الأحرف ويلتقط المقطع الأخير بعد النقطة', () => {
      expect(getServerFieldErrors(sampleError, 'code')).toEqual(['Code is required.']);
      expect(getServerFieldErrors(sampleError, 'quantity')).toEqual([
        'Quantity must be greater than zero.'
      ]);
      expect(getServerFieldErrors(sampleError, 'missing')).toEqual([]);
      expect(getServerFieldErrors(null, 'code')).toEqual([]);
    });
  });

  describe('getExactServerFieldErrors', () => {
    it('يمنع تسرّب أخطاء السطور مثل lines[0].quantity إلى الحقل العلوي quantity', () => {
      expect(getExactServerFieldErrors(sampleError, 'quantity')).toEqual([]);
      expect(getExactServerFieldErrors(sampleError, 'reference')).toEqual([
        'Reference is too long.'
      ]);
      expect(getExactServerFieldErrors(sampleError, 'LINES[0].QUANTITY')).toEqual([
        'Quantity must be greater than zero.'
      ]);
      expect(getExactServerFieldErrors(undefined, 'reference')).toEqual([]);
    });
  });

  describe('ServerErrorState', () => {
    it('يحفظ الأخطاء ويوزّعها على الحقول ويمسح حقلاً منفرداً أو جميع الأخطاء', () => {
      const state = new ServerErrorState(['code', 'name']);
      state.set(sampleError);

      expect(state.error()).toBe(sampleError);
      expect(state.messagesFor('code')).toEqual(['Code is required.']);
      expect(state.messagesFor('name')).toEqual([]);

      state.clearField('code');
      expect(state.messagesFor('code')).toEqual([]);
      expect(state.error()).toBe(sampleError);

      state.clear();
      expect(state.error()).toBeNull();
      expect(state.messagesFor('code')).toEqual([]);
    });
  });
});
