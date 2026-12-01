import { ClaimStatus } from '../core/models';

const statusLabels: Record<ClaimStatus, string> = {
  Submitted: 'Submitted',
  UnderReview: 'Under review',
  InfoRequested: 'Information requested',
  Settled: 'Settled',
  Rejected: 'Rejected',
};

export function statusLabel(status: ClaimStatus): string {
  return statusLabels[status];
}
