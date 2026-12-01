export type UserRole = 'Claimant' | 'Officer';
export type ClaimStatus = 'Submitted' | 'UnderReview' | 'InfoRequested' | 'Settled' | 'Rejected';
export type InsuranceType = 'Motor' | 'Property';
export type ClaimAction = 'Assign' | 'RequestInfo' | 'Respond' | 'SetReserve' | 'Settle' | 'Reject';

export interface User {
  id: string;
  fullName: string;
  email: string;
  role: UserRole;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  user: User;
}

export interface Policy {
  id: string;
  policyNumber: string;
  type: InsuranceType;
  market: string;
  currency: string;
  coverageLimit: number;
  startDate: string;
  endDate: string;
}

export interface ClaimSummary {
  id: string;
  claimNumber: string;
  type: InsuranceType;
  status: ClaimStatus;
  policyNumber: string;
  claimantName: string;
  assignedOfficerName: string | null;
  incidentDate: string;
  estimatedAmount: number;
  reserveAmount: number | null;
  currency: string;
  submittedAt: string;
  updatedAt: string;
}

export interface InfoRequest {
  id: string;
  question: string;
  requestedByName: string;
  requestedAt: string;
  response: string | null;
  respondedAt: string | null;
}

export interface StatusChange {
  fromStatus: ClaimStatus | null;
  toStatus: ClaimStatus;
  actorName: string;
  note: string | null;
  changedAt: string;
}

export interface ClaimDetail {
  id: string;
  claimNumber: string;
  type: InsuranceType;
  status: ClaimStatus;
  policy: Policy;
  claimantName: string;
  assignedOfficerName: string | null;
  incidentDate: string;
  location: string;
  description: string;
  estimatedAmount: number;
  reserveAmount: number | null;
  settledAmount: number | null;
  rejectionReason: string | null;
  submittedAt: string;
  decidedAt: string | null;
  infoRequests: InfoRequest[];
  timeline: StatusChange[];
  allowedActions: ClaimAction[];
}

export interface SubmitClaimRequest {
  policyId: string;
  incidentDate: string;
  location: string;
  description: string;
  estimatedAmount: number;
}

export interface QueueFilter {
  status: ClaimStatus | '';
  type: InsuranceType | '';
  assignedToMe: boolean;
}

export interface AppNotification {
  id: string;
  claimId: string;
  message: string;
  createdAt: string;
  isRead: boolean;
}

export interface ExposureBreakdown {
  name: string;
  totalReserve: number;
  claims: number;
}

export interface CurrencyExposure {
  currency: string;
  totalReserve: number;
  outstandingClaims: number;
  byStatus: ExposureBreakdown[];
  byType: ExposureBreakdown[];
}

export interface Exposure {
  byCurrency: CurrencyExposure[];
}

export interface OfficerWorkload {
  officerId: string;
  officerName: string;
  underReview: number;
  infoRequested: number;
  openClaims: number;
  decidedLast30Days: number;
  averageDaysToDecision: number | null;
}

export interface Workload {
  officers: OfficerWorkload[];
  unassignedClaims: number;
}
