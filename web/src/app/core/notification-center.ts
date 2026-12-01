import { Injectable, inject, signal } from '@angular/core';
import { ClaimsApi } from './claims-api';

@Injectable({ providedIn: 'root' })
export class NotificationCenter {
  private readonly api = inject(ClaimsApi);
  readonly unreadCount = signal(0);

  refresh(): void {
    this.api.notifications().subscribe({
      next: (notifications) => this.unreadCount.set(notifications.filter((n) => !n.isRead).length),
      error: () => {},
    });
  }

  clear(): void {
    this.unreadCount.set(0);
  }
}
