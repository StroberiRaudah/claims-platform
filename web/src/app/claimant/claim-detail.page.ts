import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ClaimsApi } from '../core/claims-api';
import { ClaimDetail } from '../core/models';
import { problemMessage } from '../core/problem';
import { ClaimFacts } from '../shared/claim-facts';
import { ClaimTimeline } from '../shared/claim-timeline';
import { InfoRequests } from '../shared/info-requests';
import { StatusBadge } from '../shared/status-badge';

@Component({
  selector: 'app-claim-detail-page',
  imports: [ReactiveFormsModule, RouterLink, StatusBadge, ClaimFacts, ClaimTimeline, InfoRequests],
  template: `
    <div class="page">
      <a class="muted small" routerLink="/claims">← My claims</a>

      @if (claim(); as claim) {
        <div class="page-header">
          <h1>{{ claim.claimNumber }}</h1>
          <app-status-badge [status]="claim.status" />
        </div>

        <div class="stack">
          @if (openRequest(); as request) {
            <form class="card stack attention" (ngSubmit)="respond()">
              <h2>Information requested</h2>
              <p class="question">{{ request.question }}</p>
              <div class="field">
                <label for="response">Your response</label>
                <textarea id="response" [formControl]="response" maxlength="2000"></textarea>
              </div>
              @if (error()) {
                <p class="error" role="alert">{{ error() }}</p>
              }
              <div>
                <button class="btn btn-primary" type="submit" [disabled]="response.invalid || busy()">Send response</button>
              </div>
            </form>
          }

          <div class="card">
            <app-claim-facts [claim]="claim" />
          </div>

          <div class="grid-2">
            <div class="card stack">
              <h2>Questions</h2>
              <app-info-requests [requests]="claim.infoRequests" />
            </div>
            <div class="card stack">
              <h2>Timeline</h2>
              <app-claim-timeline [timeline]="claim.timeline" />
            </div>
          </div>
        </div>
      } @else if (error()) {
        <p class="error">{{ error() }}</p>
      } @else {
        <p class="empty">Loading…</p>
      }
    </div>
  `,
  styles: `
    .page-header {
      margin-top: 12px;
    }

    .attention {
      border-color: var(--status-info-requested);
    }

    .question {
      margin: 0;
      white-space: pre-line;
    }
  `,
})
export class ClaimDetailPage implements OnInit {
  private readonly api = inject(ClaimsApi);

  readonly id = input.required<string>();
  protected readonly claim = signal<ClaimDetail | null>(null);
  protected readonly openRequest = computed(() => {
    const claim = this.claim();
    return claim?.allowedActions.includes('Respond')
      ? (claim.infoRequests.find((request) => request.response === null) ?? null)
      : null;
  });
  protected readonly response = new FormControl('', { nonNullable: true, validators: Validators.required });
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  ngOnInit(): void {
    this.api.claim(this.id()).subscribe({
      next: (claim) => this.claim.set(claim),
      error: (response: HttpErrorResponse) => this.error.set(problemMessage(response)),
    });
  }

  protected respond(): void {
    this.busy.set(true);
    this.error.set('');
    this.api.respond(this.id(), this.response.value).subscribe({
      next: (claim) => {
        this.claim.set(claim);
        this.response.reset();
        this.busy.set(false);
      },
      error: (response: HttpErrorResponse) => {
        this.busy.set(false);
        this.error.set(problemMessage(response));
      },
    });
  }
}
