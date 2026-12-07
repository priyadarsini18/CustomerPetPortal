export interface AddressDto {
  addressId: number;
  line1: string;
  city: string;
  state: string;
  zipCode: string;
  isPrimary: boolean;
}

export interface CustomerDto {
  customerId: number;
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  addressLine1: string;
  city: string;
  state: string;
  zipCode: string;
  communicationPreference: string;
  isActive: boolean;
  addresses: AddressDto[];
}

export interface RegisterCustomerPayload {
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  communicationPreference: string;
  addressLine1: string;
  city: string;
  state: string;
  zipCode: string;
  password: string;
  confirmPassword: string;
}

export interface LoginPayload {
  userName: string;
  password: string;
}

export interface LoginResponseDto {
  appUserId: number;
  userName: string;
  email: string;
  customerName: string;
  role: string;
  customerId: number | null;
  message: string;
}

export interface UpdateCustomerProfilePayload {
  firstName?: string;
  lastName?: string;
  phone: string;
  communicationPreference: string;
  addressLine1: string;
  city: string;
  state: string;
  zipCode: string;
}

export interface PetDto {
  petId: number;
  customerId: number;
  petName: string;
  species: string;
  breed: string;
  dateOfBirth: string;
  ageInYears: number;
  gender: string;
  hasPreExistingCondition: boolean;
  isActive: boolean;
  weight: number;
  vaccinationStatus: string;
  microchipNumber: string;
  color: string;
  policyStatus: string;
}

export interface CreatePetPayload {
  petName: string;
  species: string;
  breed: string;
  dateOfBirth: string;
  gender: string;
  hasPreExistingCondition: boolean;
  weight: number;
  vaccinationStatus: string;
  microchipNumber: string;
  color: string;
}

export interface UpdatePetPayload extends CreatePetPayload {
  isActive: boolean;
}

export interface QuoteCoverageDto {
  quoteCoverageId?: number;
  coverageType: string;
  annualLimit: number;
  deductible: number;
  reimbursementPct: number;
  wellness: boolean;
}

export interface QuoteDto {
  quoteId: number;
  quoteNumber: string;
  customerId: number;
  customerName: string;
  customerEmail: string;
  customerPhone: string;
  petId: number;
  petName: string;
  species: string;
  breed: string;
  petAge: number;
  createdDate: string;
  expiryDate: string;
  status: string;
  statusName: string;
  paymentFrequency: string;
  basePremium: number;
  ageAdjustment: number;
  wellnessAmount: number;
  discountAmount: number;
  finalPremium: number;
  annualPremium: number;
  coverage: QuoteCoverageDto;
  validationWarning?: string | null;
}

export interface CreateQuotePayload {
  customerId: number;
  petId: number;
  paymentFrequency: string;
  coverage: QuoteCoverageDto;
}

export interface ConvertQuoteResponseDto {
  quoteId: number;
  quoteNumber: string;
  quoteStatus: string;
  policyId: number;
  policyNumber: string;
}

export interface PolicyCoverageDto {
  policyCoverageId: number;
  coverageType: string;
  annualLimit: number;
  deductible: number;
  reimbursementPct: number;
  wellness: boolean;
}

export interface PolicyRenewalDto {
  renewalId: number;
  previousEndDate: string;
  newStartDate: string;
  newEndDate: string;
  previousPremium: number;
  newPremium: number;
  renewalDate: string;
}

export interface PolicyTransactionDto {
  transactionId: number;
  transactionType: string;
  effectiveDate: string;
  notes: string;
  createdDate: string;
}

export interface PolicyDto {
  policyId: number;
  policyNumber: string;
  quoteId?: number | null;
  quoteNumber?: string | null;
  customerId: number;
  customerName: string;
  customerEmail: string;
  customerPhone: string;
  petId: number;
  petName: string;
  species: string;
  breed: string;
  petAge: number;
  startDate: string;
  endDate: string;
  paymentFrequency: string;
  premium: number;
  status: string;
  coverages: PolicyCoverageDto[];
  renewals: PolicyRenewalDto[];
  transactions: PolicyTransactionDto[];
}

export interface CustomerPolicySummaryDto {
  policyId: number;
  policyNumber: string;
  quoteId?: number | null;
  quoteNumber: string;
  petId: number;
  petName: string;
  species: string;
  breed: string;
  effectiveDate: string;
  expiryDate: string;
  paymentFrequency: string;
  premium: number;
  status: string;
  coverageType: string;
  annualLimit: number;
  deductible: number;
  reimbursementPct: number;
  usedAnnualLimit: number;
  remainingAnnualLimit: number;
}

export interface ClaimItemDto {
  claimItemId?: number;
  description: string;
  amount: number;
  eligible: boolean;
}

export interface ClaimDecisionDto {
  decisionId: number;
  decision: string;
  decisionDate: string;
  reason: string;
  approvedAmount: number;
}

export interface ClaimDocumentDto {
  documentId: number;
  fileName: string;
  documentType: string;
  uploadedDate: string;
}

export interface CustomerClaimSummaryDto {
  claimId: number;
  claimNumber: string;
  policyId: number;
  policyNumber: string;
  petId: number;
  petName: string;
  treatmentDate: string;
  clinic: string;
  diagnosis: string;
  treatmentDescription: string;
  invoiceNumber: string;
  claimedAmount: number;
  approvedAmount: number;
  status: string;
  createdDate: string;
  items: ClaimItemDto[];
  decisions: ClaimDecisionDto[];
  documents: ClaimDocumentDto[];
}

export interface ClaimDto extends CustomerClaimSummaryDto {
  customerId: number;
  customerName: string;
  calculatedEligibleAmount: number;
}

export interface ClaimEligibilityDto {
  policyNumber: string;
  isEligible: boolean;
  message: string;
  startDate: string;
  endDate: string;
  annualLimit: number;
  deductible: number;
  reimbursementPct: number;
  usedAnnualLimit: number;
  remainingAnnualLimit: number;
}

export interface SubmitClaimPayload {
  policyNumber: string;
  treatmentDate: string;
  clinic: string;
  diagnosis: string;
  treatmentDescription: string;
  claimedAmount: number;
  invoiceNumber: string;
  items: ClaimItemDto[];
  documentName?: string;
  documentType?: string;
}

export interface CustomerDashboardDto {
  customerId: number;
  customerName: string;
  email: string;
  petsCount: number;
  activePoliciesCount: number;
  openClaimsCount: number;
  expiringSoonPoliciesCount: number;
  pendingQuotesCount: number;
  totalAnnualCoverage: number;
  totalApprovedReimbursements: number;
  pets: PetDto[];
  policies: CustomerPolicySummaryDto[];
  quotes: QuoteDto[];
  recentClaims: CustomerClaimSummaryDto[];
  notifications: string[];
}

export interface DbHealthDto {
  connected: boolean;
  provider: string;
  counts: {
    users: number;
    customers: number;
    pets: number;
    quotes: number;
    policies: number;
    claims: number;
  };
  checkedAtUtc: string;
}
