import { apiRequest } from './httpClient';

export type QuoteStatus = 'Draft' | 'Sent' | 'InRevision' | 'Won' | 'Lost' | 'Abandoned';
export type LossReason = 'Price' | 'Competitor' | 'Timing' | 'Other';

export interface CustomerDto {
  id: string;
  name: string;
  contactInfo: string | null;
  tags: string[];
  createdAtUtc: string;
}

export interface QuoteRevisionDto {
  id: string;
  revisionNumber: number;
  revisionLabel: string;
  amount: number;
  scopeNote: string | null;
  createdAtUtc: string;
}

export interface QuoteDto {
  id: string;
  quoteNumber: string;
  customerId: string;
  customerName: string;
  ownerUserId: string;
  ownerUserName: string;
  title: string;
  status: QuoteStatus;
  statusDisplayName: string;
  currentAmount: number;
  currentRevisionNumber: number;
  currentRevisionLabel: string;
  ageDays: number | null;
  validUntil: string | null;
  lossReason: LossReason | null;
  lossReasonDisplayName: string | null;
  createdAtUtc: string;
  closedAtUtc: string | null;
  revisions: QuoteRevisionDto[];
}

export interface PipelineSummaryDto {
  openTotalAmount: number;
  openCount: number;
  wonCount: number;
  wonTotalAmount: number;
  lostCount: number;
  lostTotalAmount: number;
  winRateByCountPercent: number | null;
  winRateByAmountPercent: number | null;
}

export interface QuotesPipelineDto {
  summary: PipelineSummaryDto;
  quotes: QuoteDto[];
}

export const quotesClient = {
  listCustomers: () => apiRequest<CustomerDto[]>('/api/v1/customers'),

  createCustomer: (payload: { name: string; contactInfo?: string; tags?: string[] }) =>
    apiRequest<CustomerDto>('/api/v1/customers', { method: 'POST', body: payload }),

  updateCustomer: (id: string, payload: { name: string; contactInfo?: string; tags?: string[] }) =>
    apiRequest<CustomerDto>(`/api/v1/customers/${id}`, { method: 'PUT', body: payload }),

  getPipeline: (status: string = 'open') =>
    apiRequest<QuotesPipelineDto>(`/api/v1/quotes?status=${encodeURIComponent(status)}`),

  createQuote: (payload: {
    customerId: string;
    title: string;
    amount: number;
    scopeNote?: string;
    validUntil?: string | null;
  }) => apiRequest<QuoteDto>('/api/v1/quotes', { method: 'POST', body: payload }),

  addRevision: (quoteId: string, payload: { amount: number; scopeNote?: string }) =>
    apiRequest<QuoteDto>(`/api/v1/quotes/${quoteId}/revisions`, {
      method: 'POST',
      body: payload,
    }),

  transitionStatus: (
    quoteId: string,
    payload: { targetStatus: QuoteStatus; lossReason?: LossReason },
  ) =>
    apiRequest<QuoteDto>(`/api/v1/quotes/${quoteId}/status`, {
      method: 'POST',
      body: payload,
    }),
};
