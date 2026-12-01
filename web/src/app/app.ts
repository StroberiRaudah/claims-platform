import { Component, effect, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth.service';
import { NotificationCenter } from './core/notification-center';

const NOTIFICATION_POLL_MS = 30_000;

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class App {
  protected readonly auth = inject(AuthService);
  protected readonly notifications = inject(NotificationCenter);
  private readonly router = inject(Router);

  constructor() {
    effect((onCleanup) => {
      if (!this.auth.user()) {
        this.notifications.clear();
        return;
      }
      this.notifications.refresh();
      const timer = setInterval(() => this.notifications.refresh(), NOTIFICATION_POLL_MS);
      onCleanup(() => clearInterval(timer));
    });
  }

  protected signOut(): void {
    this.auth.logout();
    this.router.navigateByUrl('/login');
  }
}
