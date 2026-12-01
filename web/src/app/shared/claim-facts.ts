import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { ClaimDetail } from '../core/models';

@Component({
  selector: 'app-claim-facts',
  imports: [DatePipe, DecimalPipe],
  template: `
    @let c = claim();
    <dl class="facts">
      <div>
        <dt>Policy</dt>
        <dd>{{ c.policy.policyNumber }}</dd>
      </div>
      <div>
        <dt>Type</dt>
        <dd>{{ c.type }}</dd>
      </div>
      <div>
        <dt>Incident date</dt>
        <dd>{{ c.incidentDate | date: 'd MMM y' }}</dd>
      </div>
      <div>
        <dt>Location</dt>
        <dd>{{ c.location }}</dd>
      </div>
      <div>
        <dt>Estimated amount</dt>
        <dd>{{ c.policy.currency }} {{ c.estimatedAmount | number: '1.2-2' }}</dd>
      </div>
      @if (c.reserveAmount !== null) {
        <div>
          <dt>Reserve</dt>
          <dd>{{ c.policy.currency }} {{ c.reserveAmount | number: '1.2-2' }}</dd>
        </div>
        <div>
          <dt>Coverage limit</dt>
          <dd>{{ c.policy.currency }} {{ c.policy.coverageLimit | number: '1.2-2' }}</dd>
        </div>
      }
      @if (c.settledAmount !== null) {
        <div>
          <dt>Settled amount</dt>
          <dd>{{ c.policy.currency }} {{ c.settledAmount | number: '1.2-2' }}</dd>
        </div>
      }
      <div>
        <dt>Submitted</dt>
        <dd>{{ c.submittedAt | date: 'd MMM y, HH:mm' }}</dd>
      </div>
      <div>
        <dt>Claimant</dt>
        <dd>{{ c.claimantName }}</dd>
      </div>
      <div>
        <dt>Handled by</dt>
        <dd>{{ c.assignedOfficerName ?? 'Not yet assigned' }}</dd>
      </div>
    </dl>

    <div class="description">
      <div class="muted small">What happened</div>
      <p>{{ c.description }}</p>
    </div>

    @if (c.rejectionReason) {
      <div class="description">
        <div class="muted small">Reason for rejection</div>
        <p>{{ c.rejectionReason }}</p>
      </div>
    }
  `,
  styles: `
    .description {
      margin-top: 20px;

      p {
        margin: 4px 0 0;
        white-space: pre-line;
      }
    }
  `,
})
export class ClaimFacts {
  readonly claim = input.required<ClaimDetail>();
}
