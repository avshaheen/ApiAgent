import { Injectable, signal } from '@angular/core';

export type ToastKind = 'success' | 'error' | 'info';

export interface Toast {
  id: number;
  kind: ToastKind;
  message: string;
}

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private nextId = 1;
  private readonly items = signal<Toast[]>([]);

  readonly toasts = this.items.asReadonly();

  success(message: string): void {
    this.show('success', message, 4000);
  }

  info(message: string): void {
    this.show('info', message, 4000);
  }

  error(message: string): void {
    this.show('error', message, 7000);
  }

  dismiss(id: number): void {
    this.items.update((items) => items.filter((t) => t.id !== id));
  }

  private show(kind: ToastKind, message: string, timeoutMs: number): void {
    // Avoid stacking identical messages (e.g. several failed polls).
    if (this.items().some((t) => t.message === message)) {
      return;
    }
    const id = this.nextId++;
    this.items.update((items) => [...items.slice(-4), { id, kind, message }]);
    setTimeout(() => this.dismiss(id), timeoutMs);
  }
}
