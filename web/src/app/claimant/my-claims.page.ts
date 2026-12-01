import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ClaimsApi } from '../core/claims-api';
import { ClaimSummary } from '../core/models';
import { StatusBadge } from '../shared/status-badge';

@Component({
  selector: 'app-my-claims-page',
  imports: [RouterLink, DatePipe, DecimalPipe, StatusBadge],
  template: `
    <div class="page">
      <div class="page-header">
        <h1>My claims</h1>
        <a class="btn btn-primary" routerLink="/claims/new">Report a claim</a>
      </div>

      <div class="card">
        @if (claims(); as claims) {
          @if (claims.length === 0) {
            <p class="empty">You have no claims yet.</p>
          } @else {
            <table class="table">
              <thead>
                <tr>
                  <th>Claim</th>
                  <th>Type</th>
                  <th>Incident date</th>
                  <th class="number">Estimate</th>
                  <th>Status</th>
                </tr>
              </thead>
              <tbody>
                @for (claim of claims; track claim.id) {
                  <tr class="clickable" (click)="open(claim.id)">
                    <td>
                      <strong>{{ claim.claimNumber }}</strong>
                      <div class="muted small">{{ claim.policyNumber }}</div>
                    </td>
                    <td>{{ claim.type }}</td>
                    <td>{{ claim.incidentDate | date: 'd MMM y' }}</td>
                    <td class="number">{{ claim.currency }} {{ claim.estimatedAmount | number: '1.2-2' }}</td>
                    <td><app-status-badge [status]="claim.status" /></td>
                  </tr>
                }
              </tbody>
            </table>
          }
        } @else {
          <p class="empty">Loading…</p>
        }
      </div>
    </div>
  `,
})
export class MyClaimsPage {
  private readonly api = inject(ClaimsApi);
  private readonly router = inject(Router);
  protected readonly claims = signal<ClaimSummary[] | null>(null);

  constructor() {
    this.api.myClaims().subscribe((claims) => this.claims.set(claims));
  }

  protected open(id: string): void {
    this.router.navigate(['/claims', id]);
  }
}
