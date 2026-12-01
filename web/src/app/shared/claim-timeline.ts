import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { StatusChange } from '../core/models';
import { StatusBadge } from './status-badge';

@Component({
  selector: 'app-claim-timeline',
  imports: [DatePipe, StatusBadge],
  template: `
    <ol class="timeline">
      @for (change of timeline(); track $index) {
        <li>
          <app-status-badge [status]="change.toStatus" />
          <div class="muted small">{{ change.changedAt | date: 'd MMM y, HH:mm' }} · {{ change.actorName }}</div>
          @if (change.note) {
            <div class="note">{{ change.note }}</div>
          }
        </li>
      }
    </ol>
  `,
  styles: `
    .timeline {
      list-style: none;
      margin: 0;
      padding: 0 0 0 16px;
      border-left: 2px solid var(--border);
      display: flex;
      flex-direction: column;
      gap: 18px;
    }

    .note {
      margin-top: 4px;
      font-size: 14px;
    }
  `,
})
export class ClaimTimeline {
  readonly timeline = input.required<StatusChange[]>();
}
