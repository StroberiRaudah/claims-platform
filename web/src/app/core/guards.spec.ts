import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { AuthService } from './auth.service';
import { roleGuard } from './guards';
import { User, UserRole } from './models';

const claimant: User = { id: '1', fullName: 'Amir Hassan', email: 'claimant@demo.local', role: 'Claimant' };
const officer: User = { id: '2', fullName: 'Sarah Lim', email: 'officer@demo.local', role: 'Officer' };

function runRoleGuard(signedInUser: User | null, requiredRole: UserRole) {
  TestBed.configureTestingModule({
    providers: [provideRouter([]), { provide: AuthService, useValue: { user: signal(signedInUser) } }],
  });
  return TestBed.runInInjectionContext(() =>
    roleGuard(requiredRole)({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
  );
}

function urlOf(result: unknown): string {
  return TestBed.inject(Router).serializeUrl(result as UrlTree);
}

describe('roleGuard', () => {
  it('lets an officer open officer pages', () => {
    expect(runRoleGuard(officer, 'Officer')).toBe(true);
  });

  it('lets a claimant open claimant pages', () => {
    expect(runRoleGuard(claimant, 'Claimant')).toBe(true);
  });

  it('sends a claimant away from officer pages to their claims', () => {
    expect(urlOf(runRoleGuard(claimant, 'Officer'))).toBe('/claims');
  });

  it('sends an officer away from claimant pages to the queue', () => {
    expect(urlOf(runRoleGuard(officer, 'Claimant'))).toBe('/queue');
  });

  it('sends a signed-out visitor to sign in', () => {
    expect(urlOf(runRoleGuard(null, 'Officer'))).toBe('/login');
  });
});
