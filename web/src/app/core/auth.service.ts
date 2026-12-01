import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, map, tap } from 'rxjs';
import { API_URL } from '../api-url';
import { LoginResponse, User, UserRole } from './models';

const SESSION_KEY = 'claims.session';

interface Session {
  token: string;
  expiresAt: string;
  user: User;
}

export function homeFor(role: UserRole): string {
  return role === 'Officer' ? '/queue' : '/claims';
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal<Session | null>(loadSession());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.token ?? null);

  login(email: string, password: string): Observable<User> {
    return this.http.post<LoginResponse>(`${API_URL}/api/auth/login`, { email, password }).pipe(
      tap((response) => this.store({ token: response.token, expiresAt: response.expiresAt, user: response.user })),
      map((response) => response.user),
    );
  }

  logout(): void {
    localStorage.removeItem(SESSION_KEY);
    this.session.set(null);
  }

  private store(session: Session): void {
    localStorage.setItem(SESSION_KEY, JSON.stringify(session));
    this.session.set(session);
  }
}

function loadSession(): Session | null {
  const stored = localStorage.getItem(SESSION_KEY);
  if (!stored) {
    return null;
  }

  const session = JSON.parse(stored) as Session;
  return new Date(session.expiresAt) > new Date() ? session : null;
}
