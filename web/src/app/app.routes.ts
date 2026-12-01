import { Routes } from '@angular/router';
import { homeGuard, roleGuard, signedOutGuard } from './core/guards';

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
    path: 'claims',
    canActivate: [roleGuard('Claimant')],
    loadComponent: () => import('./claimant/my-claims.page').then((m) => m.MyClaimsPage),
  },
  {
    path: 'queue',
    canActivate: [roleGuard('Officer')],
    loadComponent: () => import('./officer/queue.page').then((m) => m.QueuePage),
  },
  { path: '', pathMatch: 'full', canActivate: [homeGuard], children: [] },
  { path: '**', redirectTo: '' },
];
