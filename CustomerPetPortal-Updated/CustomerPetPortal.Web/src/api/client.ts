import type {
  ClaimDto,
  ClaimEligibilityDto,
  ConvertQuoteResponseDto,
  CreatePetPayload,
  CreateQuotePayload,
  CustomerDashboardDto,
  CustomerDto,
  CustomerPolicySummaryDto,
  DbHealthDto,
  LoginPayload,
  LoginResponseDto,
  PetDto,
  PolicyDto,
  QuoteDto,
  RegisterCustomerPayload,
  SubmitClaimPayload,
  UpdateCustomerProfilePayload,
  UpdatePetPayload,
} from '../types/portal';

const API_BASE = (import.meta.env.VITE_API_BASE_URL as string | undefined) ?? '';

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(`${API_BASE}${path}`, {
    headers: {
      'Content-Type': 'application/json',
      ...(init?.headers ?? {}),
    },
    ...init,
  });

  if (res.status === 204) {
    return undefined as T;
  }

  const text = await res.text();
  let data: Record<string, unknown> | null = null;
  try {
    data = text ? (JSON.parse(text) as Record<string, unknown>) : null;
  } catch {
    data = null;
  }

  if (!res.ok) {
    const message =
      (data?.message as string) ||
      (data?.Message as string) ||
      (data?.title as string) ||
      (data?.errors ? Object.values(data.errors as Record<string, string[]>).flat().join(' ') : '') ||
      `Request failed (${res.status})`;
    throw new Error(message);
  }

  return data as T;
}

export const portalApi = {
  checkDb: () => request<DbHealthDto>('/api/test/db'),

  registerCustomer: (payload: RegisterCustomerPayload) =>
    request<CustomerDto>('/api/customers', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  login: (payload: LoginPayload) =>
    request<LoginResponseDto>('/api/customers/login', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  getCustomers: () => request<CustomerDto[]>('/api/customers'),

  getCustomer: (customerId: number) => request<CustomerDto>(`/api/customers/${customerId}`),

  updateProfile: (customerId: number, payload: UpdateCustomerProfilePayload) =>
    request<CustomerDto>(`/api/customers/${customerId}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),

  getDashboard: (customerId: number) =>
    request<CustomerDashboardDto>(`/api/customers/${customerId}/dashboard`),

  // Pets
  getPets: (customerId: number) => request<PetDto[]>(`/api/customers/${customerId}/pets`),

  addPet: (customerId: number, payload: CreatePetPayload) =>
    request<PetDto>(`/api/customers/${customerId}/pets`, {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  updatePet: (customerId: number, petId: number, payload: UpdatePetPayload) =>
    request<PetDto>(`/api/customers/${customerId}/pets/${petId}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),

  deactivatePet: (customerId: number, petId: number) =>
    request<PetDto>(`/api/customers/${customerId}/pets/${petId}/deactivate`, {
      method: 'POST',
    }),

  deletePet: (customerId: number, petId: number) =>
    request<PetDto | void>(`/api/customers/${customerId}/pets/${petId}`, {
      method: 'DELETE',
    }),

  // Quotes
  getCustomerQuotes: (customerId: number) =>
    request<QuoteDto[]>(`/api/customers/${customerId}/quotes`),

  createQuote: (payload: CreateQuotePayload) =>
    request<QuoteDto>('/api/quotes', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  approveQuote: (quoteId: number, convertToPolicy = false) =>
    request<QuoteDto>(`/api/quotes/${quoteId}/approve`, {
      method: 'PUT',
      body: JSON.stringify({ convertToPolicy }),
    }),

  convertQuote: (quoteId: number) =>
    request<ConvertQuoteResponseDto>(`/api/quotes/${quoteId}/convert`, {
      method: 'POST',
    }),

  recalculateQuote: (quoteId: number) =>
    request<QuoteDto>(`/api/quotes/${quoteId}/recalculate`, {
      method: 'POST',
    }),

  cancelQuote: (quoteId: number) =>
    request<void>(`/api/quotes/${quoteId}`, {
      method: 'DELETE',
    }),

  // Policies
  getCustomerPolicies: (customerId: number) =>
    request<CustomerPolicySummaryDto[]>(`/api/customers/${customerId}/policies`),

  getPolicyDetails: (policyNumber: string) =>
    request<PolicyDto>(`/api/policies/${encodeURIComponent(policyNumber)}`),

  renewPolicy: (policyNumber: string, notes?: string) =>
    request<PolicyDto>(`/api/policies/${encodeURIComponent(policyNumber)}/renew`, {
      method: 'POST',
      body: JSON.stringify({ notes }),
    }),

  cancelPolicy: (policyNumber: string, reason: string) =>
    request<PolicyDto>(`/api/policies/${encodeURIComponent(policyNumber)}/cancel`, {
      method: 'POST',
      body: JSON.stringify({ reason, effectiveDate: new Date().toISOString() }),
    }),

  deactivateCustomerPolicy: (customerId: number, policyId: number) =>
    request<CustomerPolicySummaryDto>(`/api/customers/${customerId}/policies/${policyId}/deactivate`, {
      method: 'PUT',
    }),

  // Claims
  getCustomerClaims: (customerId: number) =>
    request<ClaimDto[]>(`/api/customers/${customerId}/claims`),

  checkClaimEligibility: (policyNumber: string, treatmentDate?: string) => {
    const qs = treatmentDate ? `?treatmentDate=${encodeURIComponent(treatmentDate)}` : '';
    return request<ClaimEligibilityDto>(`/api/claims/eligibility/${encodeURIComponent(policyNumber)}${qs}`);
  },

  submitCustomerClaim: (customerId: number, payload: SubmitClaimPayload) =>
    request<ClaimDto>(`/api/customers/${customerId}/claims`, {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  getClaimByNumber: (claimNumber: string) =>
    request<ClaimDto>(`/api/claims/${encodeURIComponent(claimNumber)}`),

  moveClaimToReview: (claimNumber: string) =>
    request<ClaimDto>(`/api/claims/${encodeURIComponent(claimNumber)}/review`, {
      method: 'POST',
    }),

  approveClaim: (claimNumber: string, reason?: string, partialApproval = false) =>
    request<ClaimDto>(`/api/claims/${encodeURIComponent(claimNumber)}/approve`, {
      method: 'POST',
      body: JSON.stringify({ partialApproval, reason }),
    }),

  rejectClaim: (claimNumber: string, reason: string) =>
    request<ClaimDto>(`/api/claims/${encodeURIComponent(claimNumber)}/reject`, {
      method: 'POST',
      body: JSON.stringify({ reason }),
    }),

  requestMoreInfoClaim: (claimNumber: string, reason: string) =>
    request<ClaimDto>(`/api/claims/${encodeURIComponent(claimNumber)}/request-info`, {
      method: 'POST',
      body: JSON.stringify({ reason }),
    }),

  exportExcelUrl: (entity: 'customers' | 'quotes' | 'policies' | 'claims') =>
    `${API_BASE}/api/excel/${entity}/export`,
};
