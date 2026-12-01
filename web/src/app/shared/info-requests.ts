import { DatePipe } from '@angular/common';
import { Component, input } from '@angular/core';
import { InfoRequest } from '../core/models';

@Component({
  selector: 'app-info-requests',
  imports: [DatePipe],
  template: `
    @if (requests().length === 0) {
      <p class="muted">No questions yet.</p>
    }
    <div class="stack">
      @for (request of requests(); track request.id) {
        <div class="exchange">
          <div class="muted small">{{ request.requestedByName }} · {{ request.requestedAt | date: 'd MMM y, HH:mm' }}</div>
          <p>{{ request.question }}</p>
          @if (request.response) {
            <div class="muted small">Response · {{ request.respondedAt | date: 'd MMM y, HH:mm' }}</div>
            <p>{{ request.response }}</p>
          } @else {
            <div class="muted small">Waiting for a response</div>
          }
        </div>
      }
    </div>
  `,
  styles: `
    .exchange p {
      margin: 2px 0 10px;
      white-space: pre-line;
    }
  `,
})
export class InfoRequests {
  readonly requests = input.required<InfoRequest[]>();
}
