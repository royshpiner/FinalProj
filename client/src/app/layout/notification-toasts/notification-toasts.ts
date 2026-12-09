import { Component, inject } from '@angular/core';
import { DashboardNotificationsConnection } from '../dashboard-shell/dashboard-notifications-connection';

@Component({
  selector: 'app-notification-toasts',
  templateUrl: './notification-toasts.html',
  styleUrl: './notification-toasts.scss',
})
export class NotificationToasts {
  protected readonly connection = inject(DashboardNotificationsConnection);
}
