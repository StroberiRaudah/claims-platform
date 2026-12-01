import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, inject, input, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { ClaimsApi } from '../core/claims-api';
import { ClaimAction, ClaimDetail } from '../core/models';
import { problemMessage } from '../core/problem';
import { ClaimFacts } from '../shared/claim-facts';
import { ClaimTimeline } from '../shared/claim-timeline';
import { InfoRequests } from '../shared/info-requests';
import { StatusBadge } from '../shared/status-badge';

@Component({
  selector: 'app-review-page',
  imports: [ReactiveFormsModule, RouterLink, StatusBadge, ClaimFacts, ClaimTimeline, InfoRequests],
  templateUrl: './review.page.html',
  styleUrl: './review.page.scss',
})
export class ReviewPage implements OnInit {
  private readonly api = inject(ClaimsApi);

  readonly id = input.required<string>();
  protected readonly claim = signal<ClaimDetail | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal('');

  protected readonly reserveAmount = new FormControl<number | null>(null, [Validators.required, Validators.min(0.01)]);
  protected readonly question = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(5)] });
  protected readonly settleAmount = new FormControl<number | null>(null, [Validators.required, Validators.min(0.01)]);
  protected readonly rejectReason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(5)] });

  ngOnInit(): void {
    this.api.claim(this.id()).subscribe({
      next: (claim) => this.show(claim),
      error: (response: HttpErrorResponse) => this.error.set(problemMessage(response)),
    });
  }

  protected can(action: ClaimAction): boolean {
    return this.claim()?.allowedActions.includes(action) ?? false;
  }

  protected assign(): void {
    this.run(this.api.assign(this.id()));
  }

  protected saveReserve(): void {
    this.run(this.api.setReserve(this.id(), Number(this.reserveAmount.value)));
  }

  protected requestInfo(): void {
    this.run(this.api.requestInfo(this.id(), this.question.value));
  }

  protected settle(): void {
    this.run(this.api.settle(this.id(), Number(this.settleAmount.value)));
  }

  protected reject(): void {
    this.run(this.api.reject(this.id(), this.rejectReason.value));
  }

  private run(request: Observable<ClaimDetail>): void {
    this.busy.set(true);
    this.error.set('');
    request.subscribe({
      next: (claim) => {
        this.show(claim);
        this.busy.set(false);
      },
      error: (response: HttpErrorResponse) => {
        this.busy.set(false);
        this.error.set(problemMessage(response));
      },
    });
  }

  private show(claim: ClaimDetail): void {
    this.claim.set(claim);
    this.reserveAmount.setValue(claim.reserveAmount);
    this.settleAmount.setValue(claim.reserveAmount);
    this.question.reset();
    this.rejectReason.reset();
  }
}
