import { TestBed } from '@angular/core/testing';
import { ClaimStatus } from '../core/models';
import { statusLabel } from './status';
import { StatusBadge } from './status-badge';

describe('statusLabel', () => {
  it.each<[ClaimStatus, string]>([
    ['Submitted', 'Submitted'],
    ['UnderReview', 'Under review'],
    ['InfoRequested', 'Information requested'],
    ['Settled', 'Settled'],
    ['Rejected', 'Rejected'],
  ])('labels %s as "%s"', (status, expected) => {
    expect(statusLabel(status)).toBe(expected);
  });
});

describe('StatusBadge', () => {
  it('shows a coloured dot and the word, not colour alone', async () => {
    const fixture = TestBed.createComponent(StatusBadge);
    fixture.componentRef.setInput('status', 'InfoRequested');
    await fixture.whenStable();

    const badge: HTMLElement = fixture.nativeElement.querySelector('.status');
    expect(badge.dataset['status']).toBe('InfoRequested');
    expect(badge.querySelector('.dot')).not.toBeNull();
    expect(badge.textContent?.trim()).toBe('Information requested');
  });
});
