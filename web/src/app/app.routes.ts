import { Routes } from '@angular/router';
import { homeGuard, roleGuard, signedInGuard, signedOutGuard } from './core/guards';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [signedOutGuard],
    loadComponent: () => import('./login/login.page').then((m) => m.LoginPage),
  },
  {
    path: 'claims/new',
    canActivate: [roleGuard('Claimant')],
    loadComponent: () => import('./claimant/report-claim.page').then((m) => m.ReportClaimPage),
  },
  {
    path: 'claims/:id',
    canActivate: [roleGuard('Claimant')],
    loadComponent: () => import('./claimant/claim-detail.page').then((m) => m.ClaimDetailPage),
  },
  {
    path: 'claims',
    canActivate: [roleGuard('Claimant')],
    loadComponent: () => import('./claimant/my-claims.page').then((m) => m.MyClaimsPage),
  },
  {
    path: 'queue/:id',
    canActivate: [roleGuard('Officer')],
    loadComponent: () => import('./officer/review.page').then((m) => m.ReviewPage),
  },
  {
    path: 'queue',
    canActivate: [roleGuard('Officer')],
    loadComponent: () => import('./officer/queue.page').then((m) => m.QueuePage),
  },
  {
    path: 'notifications',
    canActivate: [signedInGuard],
    loadComponent: () => import('./notifications/notifications.page').then((m) => m.NotificationsPage),
  },
  { path: '', pathMatch: 'full', canActivate: [homeGuard], children: [] },
  { path: '**', redirectTo: '' },
];
