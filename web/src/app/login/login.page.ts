import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService, homeFor } from '../core/auth.service';

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule],
  template: `
    <div class="login">
      <form class="card stack" [formGroup]="form" (ngSubmit)="signIn()">
        <h1>Sign in</h1>
        <div class="field">
          <label for="email">Email</label>
          <input id="email" type="email" formControlName="email" autocomplete="username" />
        </div>
        <div class="field">
          <label for="password">Password</label>
          <input id="password" type="password" formControlName="password" autocomplete="current-password" />
        </div>
        @if (error()) {
          <p class="error" role="alert">{{ error() }}</p>
        }
        <button class="btn btn-primary" type="submit" [disabled]="form.invalid || busy()">Sign in</button>
      </form>
    </div>
  `,
  styles: `
    .login {
      min-height: calc(100vh - 60px);
      display: grid;
      place-items: center;
      padding: 24px;
    }

    form {
      width: 100%;
      max-width: 380px;
    }
  `,
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly form = inject(NonNullableFormBuilder).group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required],
  });
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected signIn(): void {
    const { email, password } = this.form.getRawValue();
    this.busy.set(true);
    this.error.set('');

    this.auth.login(email, password).subscribe({
      next: (user) => this.router.navigateByUrl(homeFor(user.role)),
      error: (response: HttpErrorResponse) => {
        this.busy.set(false);
        this.error.set(response.error?.title ?? 'Could not sign in. Try again.');
      },
    });
  }
}
