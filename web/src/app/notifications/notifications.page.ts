import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { ClaimsApi } from '../core/claims-api';
import { AppNotification } from '../core/models';
import { NotificationCenter } from '../core/notification-center';

@Component({
  selector: 'app-notifications-page',
  imports: [DatePipe, RouterLink],
  template: `
    <div class="page page-narrow">
      <div class="page-header">
        <h1>Notifications</h1>
      </div>

      <div class="card">
        @if (notifications(); as notifications) {
          @if (notifications.length === 0) {
            <p class="empty">No notifications.</p>
          }
          <ul class="list">
            @for (notification of notifications; track notification.id) {
              <li [class.unread]="!notification.isRead">
                <a [routerLink]="[claimPath(), notification.claimId]">{{ notification.message }}</a>
                <div class="muted small">{{ notification.createdAt | date: 'd MMM y, HH:mm' }}</div>
              </li>
            }
          </ul>
        } @else {
          <p class="empty">Loading…</p>
        }
      </div>
    </div>
  `,
  styles: `
    .list {
      list-style: none;
      margin: 0;
      padding: 0;

      li {
        padding: 14px 0 14px 16px;
        border-bottom: 1px solid var(--border);
        border-left: 3px solid transparent;

        &:last-child {
          border-bottom: none;
        }

        &.unread {
          border-left-color: var(--navy);

          a {
            font-weight: 600;
          }
        }
      }

      a {
        text-decoration: none;
      }
    }
  `,
})
export class NotificationsPage {
  private readonly api = inject(ClaimsApi);
  private readonly center = inject(NotificationCenter);
  private readonly auth = inject(AuthService);

  protected readonly notifications = signal<AppNotification[] | null>(null);
  protected readonly claimPath = computed(() => (this.auth.user()?.role === 'Officer' ? '/queue' : '/claims'));

  constructor() {
    this.api.notifications().subscribe((notifications) => {
      this.notifications.set(notifications);
      this.api.markNotificationsRead().subscribe(() => this.center.clear());
    });
  }
}
