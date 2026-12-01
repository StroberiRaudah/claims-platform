import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ClaimsApi } from '../core/claims-api';
import { ClaimDetail, Policy } from '../core/models';
import { problemMessage } from '../core/problem';
import { StatusBadge } from '../shared/status-badge';

@Component({
  selector: 'app-report-claim-page',
  imports: [ReactiveFormsModule, RouterLink, StatusBadge],
  template: `
    <div class="page page-narrow">
      @if (submitted(); as claim) {
        <div class="card stack">
          <h1>Claim submitted</h1>
          <div>
            <div class="muted small">Claim number</div>
            <div class="claim-number">{{ claim.claimNumber }}</div>
          </div>
          <app-status-badge [status]="claim.status" />
          <div class="row">
            <a class="btn btn-primary" [routerLink]="['/claims', claim.id]">View claim</a>
            <a class="btn" routerLink="/claims">My claims</a>
          </div>
        </div>
      } @else {
        <div class="page-header">
          <h1>Report a claim</h1>
        </div>

        <form class="card stack" [formGroup]="form" (ngSubmit)="submit()">
          <div class="field">
            <label for="policy">Policy</label>
            <select id="policy" formControlName="policyId">
              <option value="" disabled>Select a policy</option>
              @for (policy of policies(); track policy.id) {
                <option [value]="policy.id">{{ policy.policyNumber }} · {{ policy.type }} · {{ policy.market }}</option>
              }
            </select>
          </div>

          <div class="field">
            <label for="incidentDate">Date of incident</label>
            <input id="incidentDate" type="date" formControlName="incidentDate" [max]="today" />
          </div>

          <div class="field">
            <label for="location">Location</label>
            <input id="location" type="text" formControlName="location" maxlength="200" />
          </div>

          <div class="field">
            <label for="description">What happened</label>
            <textarea id="description" formControlName="description" maxlength="2000"></textarea>
          </div>

          <div class="field">
            <label for="estimatedAmount">Estimated amount{{ currency() ? ' (' + currency() + ')' : '' }}</label>
            <input id="estimatedAmount" type="number" min="0.01" step="0.01" formControlName="estimatedAmount" />
          </div>

          @if (error()) {
            <p class="error" role="alert">{{ error() }}</p>
          }

          <div class="row">
            <button class="btn btn-primary" type="submit" [disabled]="form.invalid || busy()">Submit claim</button>
            <a class="btn" routerLink="/claims">Cancel</a>
          </div>
        </form>
      }
    </div>
  `,
  styles: `
    .claim-number {
      font-size: 24px;
      font-weight: 600;
      letter-spacing: 0.01em;
    }
  `,
})
export class ReportClaimPage {
  private readonly api = inject(ClaimsApi);

  protected readonly today = new Date().toISOString().slice(0, 10);
  protected readonly policies = toSignal(this.api.myPolicies(), { initialValue: [] as Policy[] });
  protected readonly form = inject(NonNullableFormBuilder).group({
    policyId: ['', Validators.required],
    incidentDate: [this.today, Validators.required],
    location: ['', [Validators.required, Validators.minLength(3)]],
    description: ['', [Validators.required, Validators.minLength(10)]],
    estimatedAmount: [null as number | null, [Validators.required, Validators.min(0.01)]],
  });
  private readonly selectedPolicyId = toSignal(this.form.controls.policyId.valueChanges, { initialValue: '' });
  protected readonly currency = computed(
    () => this.policies().find((policy) => policy.id === this.selectedPolicyId())?.currency ?? '',
  );
  protected readonly submitted = signal<ClaimDetail | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected submit(): void {
    const value = this.form.getRawValue();
    this.busy.set(true);
    this.error.set('');

    this.api
      .submit({
        policyId: value.policyId,
        incidentDate: value.incidentDate,
        location: value.location,
        description: value.description,
        estimatedAmount: Number(value.estimatedAmount),
      })
      .subscribe({
        next: (claim) => this.submitted.set(claim),
        error: (response: HttpErrorResponse) => {
          this.busy.set(false);
          this.error.set(problemMessage(response));
        },
      });
  }
}
