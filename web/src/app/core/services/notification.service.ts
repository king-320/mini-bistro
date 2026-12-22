import { Injectable, signal } from '@angular/core';

export type NotificationKind = 'success' | 'error' | 'info';

export interface NotificationItem {
  id: number;
  kind: NotificationKind;
  message: string;
}

/**
 * خدمة إشعارات خفيفة (Toast) مبنية على Angular Signals بدون أي حزم خارجية.
 * تحفظ معرّف setTimeout لكل إشعار وتلغيه عبر clearTimeout عند الإغلاق اليدوي أو المسح الكامل
 * لمنع أي مؤقتات معلّقة.
 */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly itemsSignal = signal<NotificationItem[]>([]);
  private readonly timers = new Map<number, ReturnType<typeof setTimeout>>();
  private nextId = 1;

  /** قائمة الإشعارات النشطة حالياً للقراءة فقط. */
  readonly notifications = this.itemsSignal.asReadonly();

  /** يعرض إشعار نجاح مؤقت. */
  success(message: string, durationMs = 4000): void {
    this.show('success', message, durationMs);
  }

  /** يعرض إشعار خطأ لمدة أطول لإتاحة قراءة الرسالة. */
  error(message: string, durationMs = 6000): void {
    this.show('error', message, durationMs);
  }

  /** يعرض إشعار معلومة عامة. */
  info(message: string, durationMs = 4000): void {
    this.show('info', message, durationMs);
  }

  /** يُغلق إشعاراً محدداً ويلغي مؤقته النشط فوراً إن وُجد. */
  dismiss(id: number): void {
    const timer = this.timers.get(id);
    if (timer !== undefined) {
      clearTimeout(timer);
      this.timers.delete(id);
    }

    this.itemsSignal.update((current) => current.filter((item) => item.id !== id));
  }

  /** يمسح جميع الإشعارات النشطة ويلغي جميع المؤقتات المرتبطة بها. */
  clearAll(): void {
    for (const timer of this.timers.values()) {
      clearTimeout(timer);
    }
    this.timers.clear();
    this.itemsSignal.set([]);
  }

  private show(kind: NotificationKind, message: string, durationMs: number): void {
    const id = this.nextId++;
    this.itemsSignal.update((current) => [...current, { id, kind, message }]);

    if (durationMs > 0) {
      const timer = setTimeout(() => this.dismiss(id), durationMs);
      this.timers.set(id, timer);
    }
  }
}
