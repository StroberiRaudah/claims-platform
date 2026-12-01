import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { ClaimsApi } from '../core/claims-api';
import { ClaimStatus, ClaimSummary, InsuranceType, QueueFilter } from '../core/models';
import { problemMessage } from '../core/problem';
import { statusLabel } from '../shared/status';
import { StatusBadge } from '../shared/status-badge';

const DAY_MS = 24 * 60 * 60 * 1000;

@Component({
  selector: 'app-queue-page',
  imports: [DecimalPipe, StatusBadge],
  template: `
    <div class="page">
      <div class="page-header">
        <h1>Queue</h1>
      </div>

      <div class="filters row">
        <select aria-label="Status" [value]="filter().status" (change)="setStatus($any($event.target).value)">
          <option value="">All statuses</option>
          @for (status of statuses; track status) {
            <option [value]="status">{{ statusLabel(status) }}</option>
          }
        </select>
        <select aria-label="Type" [value]="filter().type" (change)="setType($any($event.target).value)">
          <option value="">All types</option>
          @for (type of types; track type) {
            <option [value]="type">{{ type }}</option>
          }
        </select>
        <label class="row checkbox">
          <input type="checkbox" [checked]="filter().assignedToMe" (change)="setAssignedToMe($any($event.target).checked)" />
          Assigned to me
        </label>
      </div>

      @if (error()) {
        <p class="error" role="alert">{{ error() }}</p>
      }

      <div class="card">
        @if (claims(); as claims) {
          @if (claims.length === 0) {
            <p class="empty">No claims match these filters.</p>
          } @else {
            <table class="table">
              <thead>
                <tr>
                  <th>Claim</th>
                  <th>Type</th>
                  <th class="number">Age</th>
                  <th class="number">Reserve</th>
                  <th>Handled by</th>
                  <th>Status</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                @for (claim of claims; track claim.id) {
                  <tr class="clickable" (click)="open(claim.id)">
                    <td>
                      <strong>{{ claim.claimNumber }}</strong>
                      <div class="muted small">{{ claim.claimantName }}</div>
                    </td>
                    <td>{{ claim.type }}</td>
                    <td class="number">{{ ageInDays(claim.submittedAt) }}d</td>
                    <td class="number">{{ claim.currency }} {{ claim.reserveAmount | number: '1.2-2' }}</td>
                    <td>{{ claim.assignedOfficerName ?? '—' }}</td>
                    <td><app-status-badge [status]="claim.status" /></td>
                    <td class="number">
                      @if (claim.status === 'Submitted') {
                        <button class="btn btn-primary" type="button" [disabled]="busy()" (click)="assign(claim.id, $event)">
                          Assign to me
                        </button>
                      }
                    </td>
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
  styles: `
    .filters {
      margin-bottom: 16px;

      select {
        width: auto;
        min-width: 180px;
      }
    }

    .checkbox {
      gap: 8px;
      font-size: 14px;
      font-weight: 500;
    }
  `,
})
export class QueuePage {
  private readonly api = inject(ClaimsApi);
  private readonly router = inject(Router);

  protected readonly statuses: ClaimStatus[] = ['Submitted', 'UnderReview', 'InfoRequested', 'Settled', 'Rejected'];
  protected readonly types: InsuranceType[] = ['Motor', 'Property'];
  protected readonly statusLabel = statusLabel;
  protected readonly filter = signal<QueueFilter>({ status: '', type: '', assignedToMe: false });
  protected readonly claims = signal<ClaimSummary[] | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  constructor() {
    this.load();
  }

  protected setStatus(status: ClaimStatus | ''): void {
    this.filter.update((filter) => ({ ...filter, status }));
    this.load();
  }

  protected setType(type: InsuranceType | ''): void {
    this.filter.update((filter) => ({ ...filter, type }));
    this.load();
  }

  protected setAssignedToMe(assignedToMe: boolean): void {
    this.filter.update((filter) => ({ ...filter, assignedToMe }));
    this.load();
  }

  protected ageInDays(submittedAt: string): number {
    return Math.floor((Date.now() - new Date(submittedAt).getTime()) / DAY_MS);
  }

  protected open(id: string): void {
    this.router.navigate(['/queue', id]);
  }

  protected assign(id: string, event: Event): void {
    event.stopPropagation();
    this.busy.set(true);
    this.error.set('');
    this.api.assign(id).subscribe({
      next: () => this.router.navigate(['/queue', id]),
      error: (response: HttpErrorResponse) => {
        this.busy.set(false);
        this.error.set(problemMessage(response));
        this.load();
      },
    });
  }

  private load(): void {
    this.api.queue(this.filter()).subscribe((claims) => this.claims.set(claims));
  }
}
