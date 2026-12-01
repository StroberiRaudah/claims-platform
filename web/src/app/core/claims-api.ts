import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { API_URL } from '../api-url';
import {
  AppNotification,
  ClaimDetail,
  ClaimSummary,
  Exposure,
  Policy,
  QueueFilter,
  SubmitClaimRequest,
  Workload,
} from './models';

@Injectable({ providedIn: 'root' })
export class ClaimsApi {
  private readonly http = inject(HttpClient);
  private readonly api = `${API_URL}/api`;

  myPolicies() {
    return this.http.get<Policy[]>(`${this.api}/policies/mine`);
  }

  submit(request: SubmitClaimRequest) {
    return this.http.post<ClaimDetail>(`${this.api}/claims`, request);
  }

  myClaims() {
    return this.http.get<ClaimSummary[]>(`${this.api}/claims/mine`);
  }

  claim(id: string) {
    return this.http.get<ClaimDetail>(`${this.api}/claims/${id}`);
  }

  respond(id: string, response: string) {
    return this.http.post<ClaimDetail>(`${this.api}/claims/${id}/respond`, { response });
  }

  queue(filter: QueueFilter) {
    let params = new HttpParams();
    if (filter.status) {
      params = params.set('status', filter.status);
    }
    if (filter.type) {
      params = params.set('type', filter.type);
    }
    if (filter.assignedToMe) {
      params = params.set('assignedToMe', true);
    }
    return this.http.get<ClaimSummary[]>(`${this.api}/claims`, { params });
  }

  assign(id: string) {
    return this.http.post<ClaimDetail>(`${this.api}/claims/${id}/assign`, null);
  }

  requestInfo(id: string, question: string) {
    return this.http.post<ClaimDetail>(`${this.api}/claims/${id}/request-info`, { question });
  }

  setReserve(id: string, amount: number) {
    return this.http.post<ClaimDetail>(`${this.api}/claims/${id}/reserve`, { amount });
  }

  settle(id: string, amount: number) {
    return this.http.post<ClaimDetail>(`${this.api}/claims/${id}/settle`, { amount });
  }

  reject(id: string, reason: string) {
    return this.http.post<ClaimDetail>(`${this.api}/claims/${id}/reject`, { reason });
  }

  exposure() {
    return this.http.get<Exposure>(`${this.api}/dashboard/exposure`);
  }

  workload() {
    return this.http.get<Workload>(`${this.api}/dashboard/workload`);
  }

  notifications() {
    return this.http.get<AppNotification[]>(`${this.api}/notifications/mine`);
  }

  markNotificationsRead() {
    return this.http.post<void>(`${this.api}/notifications/mine/read`, null);
  }
}
