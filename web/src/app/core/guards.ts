import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService, homeFor } from './auth.service';
import { UserRole } from './models';

export function roleGuard(role: UserRole): CanActivateFn {
  return () => {
    const user = inject(AuthService).user();
    const router = inject(Router);

    if (!user) {
      return router.createUrlTree(['/login']);
    }

    return user.role === role ? true : router.createUrlTree([homeFor(user.role)]);
  };
}

export const signedInGuard: CanActivateFn = () =>
  inject(AuthService).user() ? true : inject(Router).createUrlTree(['/login']);

export const homeGuard: CanActivateFn = () => {
  const user = inject(AuthService).user();
  return inject(Router).createUrlTree([user ? homeFor(user.role) : '/login']);
};

export const signedOutGuard: CanActivateFn = () => {
  const user = inject(AuthService).user();
  return user ? inject(Router).createUrlTree([homeFor(user.role)]) : true;
};
