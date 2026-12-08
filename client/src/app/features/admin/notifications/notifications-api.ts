import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';

export type NotificationSeverity = 'Info' | 'Warning' | 'Critical';

export interface CreateNotificationRequest {
  readonly title: string;
  readonly body: string;
  readonly severity: NotificationSeverity;
}

export interface NotificationItem extends CreateNotificationRequest {
  readonly id: string;
  readonly createdAt: string;
  readonly sentBy: string;
}

@Injectable({ providedIn: 'root' })
export class NotificationsApi {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/notifications';

  create(request: CreateNotificationRequest) {
    return this.http.post<NotificationItem>(this.url, request, { timeout: 15_000 });
  }

  list() {
    return this.http.get<NotificationItem[]>(this.url, { timeout: 15_000 });
  }
}
