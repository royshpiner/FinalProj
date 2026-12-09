import { DestroyRef, inject, Injectable, signal } from '@angular/core';
import { HubConnectionBuilder, HttpTransportType } from '@microsoft/signalr';
import type { NotificationItem } from '../../features/admin/notifications/notifications-api';

type LiveNotification = Pick<NotificationItem, 'id' | 'title' | 'body' | 'severity'>;

@Injectable()
export class DashboardNotificationsConnection {
  private readonly toastList = signal<LiveNotification[]>([]);
  readonly toasts = this.toastList.asReadonly();

  private readonly timers = new Map<string, ReturnType<typeof setTimeout>>();

  private readonly hub = new HubConnectionBuilder()
    .withUrl('/api/hubs/notifications', {
      transport: HttpTransportType.WebSockets,
      skipNegotiation: true,
    })
    .withAutomaticReconnect()
    .build();

  constructor() {
    this.hub.on('NotificationReceived', (notification: LiveNotification) => {
      if (this.toastList().some((toast) => toast.id === notification.id)) {
        return;
      }

      this.toastList.update((toasts) => [notification, ...toasts]);

      if (notification.severity === 'Info') {
        const timer = setTimeout(() => this.dismiss(notification.id), 5_000);
        this.timers.set(notification.id, timer);
      }
    });

    inject(DestroyRef).onDestroy(() => {
      for (const timer of this.timers.values()) {
        clearTimeout(timer);
      }
      this.timers.clear();
    });
  }

  start(): Promise<void> {
    return this.hub.start();
  }

  stop(): Promise<void> {
    return this.hub.stop();
  }

  dismiss(id: string): void {
    const timer = this.timers.get(id);
    if (timer !== undefined) {
      clearTimeout(timer);
      this.timers.delete(id);
    }

    this.toastList.update((toasts) => toasts.filter((toast) => toast.id !== id));
  }
}
