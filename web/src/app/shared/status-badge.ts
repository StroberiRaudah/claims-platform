import { Component, computed, input } from '@angular/core';
import { ClaimStatus } from '../core/models';
import { statusLabel } from './status';

@Component({
  selector: 'app-status-badge',
  template: `<span class="status" [attr.data-status]="status()"><span class="dot" aria-hidden="true"></span>{{ label() }}</span>`,
  styles: `
    .status {
      display: inline-flex;
      align-items: center;
      gap: 8px;
      font-size: 14px;
      font-weight: 500;
      white-space: nowrap;
    }

    .dot {
      width: 8px;
      height: 8px;
      border-radius: 50%;
    }

    [data-status='Submitted'] .dot {
      background: var(--status-submitted);
    }

    [data-status='UnderReview'] .dot {
      background: var(--status-under-review);
    }

    [data-status='InfoRequested'] .dot {
      background: var(--status-info-requested);
    }

    [data-status='Settled'] .dot {
      background: var(--status-settled);
    }

    [data-status='Rejected'] .dot {
      background: var(--status-rejected);
    }
  `,
})
export class StatusBadge {
  readonly status = input.required<ClaimStatus>();
  protected readonly label = computed(() => statusLabel(this.status()));
}
