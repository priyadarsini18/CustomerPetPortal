import React, { useEffect, useMemo, useState } from 'react';
import {
  AlertCircle,
  CheckCircle2,
  ClipboardList,
  Download,
  FileCheck2,
  FilePlus2,
  HelpCircle,
  Plus,
  Receipt,
  SearchCheck,
  ShieldCheck,
  Trash2,
  XCircle,
} from 'lucide-react';
import { portalApi } from '../api/client';
import type {
  ClaimDto,
  ClaimEligibilityDto,
  ClaimItemDto,
  CustomerPolicySummaryDto,
} from '../types/portal';

interface ClaimsViewProps {
  customerId: number;
  policies: CustomerPolicySummaryDto[];
  claims: ClaimDto[];
  initialPolicyNumber?: string | null;
  onRefresh: () => Promise<void>;
}

const CLAIM_STEPS = ['Submitted', 'Under Review', 'Finalized'];

export const ClaimsView: React.FC<ClaimsViewProps> = ({
  customerId,
  policies,
  claims,
  initialPolicyNumber,
  onRefresh,
}) => {
  const activePolicies = policies.filter(
    (p) => p.status === 'Active' || p.status === 'Expiring Soon'
  );

  const [policyNumber, setPolicyNumber] = useState(
    initialPolicyNumber || activePolicies[0]?.policyNumber || ''
  );
  const [treatmentDate, setTreatmentDate] = useState(
    new Date().toISOString().slice(0, 10)
  );
  const [eligibility, setEligibility] = useState<ClaimEligibilityDto | null>(null);
  const [checkingElig, setCheckingElig] = useState(false);

  const [clinic, setClinic] = useState('');
  const [diagnosis, setDiagnosis] = useState('');
  const [treatmentDescription, setTreatmentDescription] = useState('');
  const [invoiceNumber, setInvoiceNumber] = useState('');
  const [documentName, setDocumentName] = useState('');
  const [documentType, setDocumentType] = useState('Vet Invoice');
  const [items, setItems] = useState<ClaimItemDto[]>([
    { description: 'Veterinary Exam & Consultation', amount: 120, eligible: true },
    { description: 'Diagnostics / Medication', amount: 180, eligible: true },
  ]);

  const [submitting, setSubmitting] = useState(false);
  const [adjusterMode, setAdjusterMode] = useState(false);
  const [expandedClaim, setExpandedClaim] = useState<string | null>(null);
  const [msg, setMsg] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  useEffect(() => {
    if (initialPolicyNumber) {
      setPolicyNumber(initialPolicyNumber);
    } else if (!policyNumber && activePolicies[0]) {
      setPolicyNumber(activePolicies[0].policyNumber);
    }
  }, [initialPolicyNumber, activePolicies, policyNumber]);

  const checkEligibility = async (polNum = policyNumber, tDate = treatmentDate) => {
    if (!polNum) return;
    setCheckingElig(true);
    try {
      const res = await portalApi.checkClaimEligibility(polNum, `${tDate}T00:00:00`);
      setEligibility(res);
    } catch {
      setEligibility(null);
    } finally {
      setCheckingElig(false);
    }
  };

  useEffect(() => {
    if (policyNumber) {
      void checkEligibility(policyNumber, treatmentDate);
    }
  }, [policyNumber, treatmentDate]);

  const totalClaimed = useMemo(
    () => items.reduce((sum, item) => sum + (Number(item.amount) || 0), 0),
    [items]
  );

  const eligibleItemsTotal = useMemo(
    () =>
      items
        .filter((i) => i.eligible)
        .reduce((sum, item) => sum + (Number(item.amount) || 0), 0),
    [items]
  );

  const estimatedReimbursement = useMemo(() => {
    if (!eligibility) return 0;
    const afterDeductible = Math.max(0, eligibleItemsTotal - eligibility.deductible);
    const pctAmt = afterDeductible * (eligibility.reimbursementPct / 100);
    return Math.min(pctAmt, eligibility.remainingAnnualLimit);
  }, [eligibility, eligibleItemsTotal]);

  const handleAddItem = () => {
    setItems([...items, { description: '', amount: 0, eligible: true }]);
  };

  const handleRemoveItem = (idx: number) => {
    if (items.length <= 1) return;
    setItems(items.filter((_, i) => i !== idx));
  };

  const handleSubmitClaim = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!policyNumber) {
      setMsg({ type: 'err', text: 'Select an active policy first.' });
      return;
    }
    if (totalClaimed <= 0) {
      setMsg({ type: 'err', text: 'Claimed amount must be greater than $0.' });
      return;
    }

    setSubmitting(true);
    setMsg(null);
    try {
      const created = await portalApi.submitCustomerClaim(customerId, {
        policyNumber,
        treatmentDate: `${treatmentDate}T00:00:00`,
        clinic: clinic.trim(),
        diagnosis: diagnosis.trim(),
        treatmentDescription: treatmentDescription.trim(),
        claimedAmount: Number(totalClaimed.toFixed(2)),
        invoiceNumber: invoiceNumber.trim(),
        items: items
          .filter((i) => i.description.trim() && Number(i.amount) > 0)
          .map((i) => ({
            description: i.description.trim(),
            amount: Number(i.amount),
            eligible: i.eligible,
          })),
        documentName: documentName.trim() || undefined,
        documentType,
      });

      setMsg({
        type: 'ok',
        text: `Claim ${created.claimNumber} submitted! Estimated eligible payout: $${created.calculatedEligibleAmount.toFixed(2)}.`,
      });
      setClinic('');
      setDiagnosis('');
      setTreatmentDescription('');
      setInvoiceNumber('');
      setDocumentName('');
      await onRefresh();
    } catch (err) {
      setMsg({ type: 'err', text: err instanceof Error ? err.message : 'Claim submission failed.' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleAdjusterAction = async (
    claimNumber: string,
    action: 'review' | 'approve' | 'partial' | 'moreinfo' | 'reject'
  ) => {
    setMsg(null);
    try {
      if (action === 'review') {
        await portalApi.moveClaimToReview(claimNumber);
      } else if (action === 'approve') {
        await portalApi.approveClaim(claimNumber, 'Approved by claims adjuster', false);
      } else if (action === 'partial') {
        await portalApi.approveClaim(claimNumber, 'Partially approved per policy limits', true);
      } else if (action === 'moreinfo') {
        const reason = prompt('What additional documentation is needed?', 'Please upload itemized vet clinical notes.');
        if (!reason) return;
        await portalApi.requestMoreInfoClaim(claimNumber, reason);
      } else if (action === 'reject') {
        const reason = prompt('Reason for rejection:', 'Condition excluded under waiting period.');
        if (!reason) return;
        await portalApi.rejectClaim(claimNumber, reason);
      }
      setMsg({ type: 'ok', text: `Updated claim ${claimNumber} workflow status.` });
      await onRefresh();
    } catch (err) {
      setMsg({ type: 'err', text: err instanceof Error ? err.message : 'Workflow action failed.' });
    }
  };

  const getStepIndex = (status: string) => {
    if (status === 'Submitted' || status === 'More Information Required') return 0;
    if (status === 'Under Review') return 1;
    return 2;
  };

  return (
    <div className="space-y-6 animate-slide-up">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold text-slate-900 flex items-center gap-2">
            <ClipboardList className="w-6 h-6 text-[#FF6B4A]" />
            Veterinary Claims &amp; Reimbursements
          </h1>
          <p className="text-sm text-slate-500">
            Verify live policy eligibility, itemize vet invoices, attach receipts, and track claim adjudication.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          <button
            type="button"
            onClick={() => setAdjusterMode((v) => !v)}
            className={`inline-flex items-center gap-2 px-3.5 py-2 rounded-xl border text-xs font-bold transition cursor-pointer ${
              adjusterMode
                ? 'bg-[#0F4C5C] border-[#0F4C5C] text-white'
                : 'bg-white border-slate-200 text-slate-700 hover:bg-slate-50'
            }`}
          >
            <ShieldCheck className="w-4 h-4" />
            {adjusterMode ? 'Adjuster Workbench: ON' : 'Adjuster Workbench Mode'}
          </button>

          <a
            href={portalApi.exportExcelUrl('claims')}
            className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl border border-slate-200 bg-white hover:bg-slate-50 text-slate-700 font-bold text-xs"
          >
            <Download className="w-4 h-4" />
            Export Excel
          </a>
        </div>
      </div>

      {msg && (
        <div
          className={`p-4 rounded-2xl border flex items-center gap-3 text-sm ${
            msg.type === 'ok'
              ? 'bg-emerald-50 border-emerald-200 text-emerald-800'
              : 'bg-rose-50 border-rose-200 text-rose-800'
          }`}
        >
          {msg.type === 'ok' ? (
            <CheckCircle2 className="w-5 h-5 text-emerald-600 shrink-0" />
          ) : (
            <AlertCircle className="w-5 h-5 text-rose-600 shrink-0" />
          )}
          <span>{msg.text}</span>
        </div>
      )}

      {/* Guided Claim Submission + Live Payout Estimator */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <form
          onSubmit={handleSubmitClaim}
          className="lg:col-span-2 bg-white rounded-3xl border border-slate-200/90 p-6 sm:p-7 shadow-sm space-y-5"
        >
          <div className="flex items-center justify-between">
            <h2 className="text-lg font-extrabold text-slate-900 flex items-center gap-2">
              <FilePlus2 className="w-5 h-5 text-[#0F4C5C]" />
              Submit New Vet Claim
            </h2>
            <span className="text-xs font-semibold text-slate-500">Paperless EOB Processing</span>
          </div>

          {activePolicies.length === 0 ? (
            <div className="p-4 rounded-2xl bg-amber-50 border border-amber-200 text-xs text-amber-800 font-semibold">
              You need at least one Active policy to submit a claim. Approve &amp; convert a quote first.
            </div>
          ) : (
            <>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Active Policy *
                  </label>
                  <select
                    value={policyNumber}
                    onChange={(e) => setPolicyNumber(e.target.value)}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50 font-semibold text-sm outline-none focus:border-[#0F4C5C]"
                  >
                    {activePolicies.map((p) => (
                      <option key={p.policyId} value={p.policyNumber}>
                        {p.policyNumber} &mdash; {p.petName} ({p.coverageType})
                      </option>
                    ))}
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Treatment Date *
                  </label>
                  <input
                    type="date"
                    required
                    value={treatmentDate}
                    onChange={(e) => setTreatmentDate(e.target.value)}
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50 text-sm outline-none focus:border-[#0F4C5C]"
                  />
                </div>
              </div>

              {/* Live Eligibility Banner */}
              <div
                className={`p-3.5 rounded-2xl border text-xs flex items-center justify-between gap-3 ${
                  checkingElig
                    ? 'bg-slate-50 border-slate-200 text-slate-600'
                    : eligibility?.isEligible
                    ? 'bg-emerald-50 border-emerald-200 text-emerald-900'
                    : 'bg-rose-50 border-rose-200 text-rose-800'
                }`}
              >
                <div className="flex items-center gap-2">
                  <SearchCheck className="w-4 h-4 shrink-0" />
                  <span>
                    {checkingElig
                      ? 'Checking Supabase policy eligibility...'
                      : eligibility?.message || 'Select policy & date to check eligibility'}
                  </span>
                </div>
                {eligibility && (
                  <span className="font-extrabold shrink-0">
                    Remaining Limit: ${eligibility.remainingAnnualLimit.toLocaleString()}
                  </span>
                )}
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Veterinary Clinic *
                  </label>
                  <input
                    type="text"
                    required
                    value={clinic}
                    onChange={(e) => setClinic(e.target.value)}
                    placeholder="Paws & Care Vet Clinic"
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Diagnosis *
                  </label>
                  <input
                    type="text"
                    required
                    value={diagnosis}
                    onChange={(e) => setDiagnosis(e.target.value)}
                    placeholder="Acute Gastroenteritis"
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Invoice Number *
                  </label>
                  <input
                    type="text"
                    required
                    value={invoiceNumber}
                    onChange={(e) => setInvoiceNumber(e.target.value)}
                    placeholder="INV-2026-1001"
                    className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                  Treatment Summary
                </label>
                <textarea
                  rows={2}
                  value={treatmentDescription}
                  onChange={(e) => setTreatmentDescription(e.target.value)}
                  placeholder="Describe symptoms, procedures performed, or prescribed medications..."
                  className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                />
              </div>

              {/* Itemized Vet Bill Builder */}
              <div className="space-y-2.5">
                <div className="flex items-center justify-between">
                  <label className="text-xs font-bold uppercase tracking-wider text-slate-600">
                    Itemized Invoice Line Items
                  </label>
                  <button
                    type="button"
                    onClick={handleAddItem}
                    className="inline-flex items-center gap-1 text-xs font-bold text-[#0F4C5C] hover:underline cursor-pointer"
                  >
                    <Plus className="w-3.5 h-3.5" />
                    Add Line Item
                  </button>
                </div>

                {items.map((item, idx) => (
                  <div key={idx} className="grid grid-cols-12 gap-2 items-center">
                    <input
                      type="text"
                      required
                      value={item.description}
                      onChange={(e) => {
                        const next = [...items];
                        next[idx].description = e.target.value;
                        setItems(next);
                      }}
                      placeholder="Service / medication description"
                      className="col-span-6 px-3 py-2 rounded-xl border border-slate-200 text-xs outline-none focus:border-[#0F4C5C]"
                    />
                    <input
                      type="number"
                      step="0.01"
                      min="0"
                      required
                      value={item.amount}
                      onChange={(e) => {
                        const next = [...items];
                        next[idx].amount = Number(e.target.value);
                        setItems(next);
                      }}
                      className="col-span-3 px-3 py-2 rounded-xl border border-slate-200 text-xs outline-none focus:border-[#0F4C5C]"
                    />
                    <label className="col-span-2 inline-flex items-center gap-1 text-[11px] font-semibold text-slate-600">
                      <input
                        type="checkbox"
                        checked={item.eligible}
                        onChange={(e) => {
                          const next = [...items];
                          next[idx].eligible = e.target.checked;
                          setItems(next);
                        }}
                        className="accent-[#0F4C5C]"
                      />
                      Eligible
                    </label>
                    <button
                      type="button"
                      onClick={() => handleRemoveItem(idx)}
                      className="col-span-1 p-1.5 text-slate-400 hover:text-rose-600 cursor-pointer"
                    >
                      <Trash2 className="w-4 h-4" />
                    </button>
                  </div>
                ))}
              </div>

              {/* Document Upload Metadata */}
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 pt-2 border-t border-slate-100">
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Attach Receipt / Vet Bill Filename
                  </label>
                  <div className="flex gap-2">
                    <input
                      type="text"
                      value={documentName}
                      onChange={(e) => setDocumentName(e.target.value)}
                      placeholder="vet-invoice-1001.pdf"
                      className="flex-1 px-3 py-2 rounded-xl border border-slate-200 bg-slate-50 text-xs outline-none"
                    />
                    <label className="px-3 py-2 rounded-xl border border-slate-200 bg-white hover:bg-slate-50 text-xs font-bold text-slate-700 cursor-pointer">
                      Browse
                      <input
                        type="file"
                        className="hidden"
                        onChange={(e) => {
                          const file = e.target.files?.[0];
                          if (file) setDocumentName(file.name);
                        }}
                      />
                    </label>
                  </div>
                </div>
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Document Category
                  </label>
                  <select
                    value={documentType}
                    onChange={(e) => setDocumentType(e.target.value)}
                    className="w-full px-3 py-2 rounded-xl border border-slate-200 bg-slate-50 text-xs font-semibold outline-none"
                  >
                    <option value="Vet Invoice">Vet Invoice</option>
                    <option value="Medical Record">Medical Record / SOAP Notes</option>
                    <option value="Lab Report">Diagnostic / Lab Report</option>
                    <option value="Prescription">Pharmacy Receipt</option>
                  </select>
                </div>
              </div>

              <button
                type="submit"
                disabled={submitting || !eligibility?.isEligible}
                className="w-full py-3.5 rounded-xl bg-[#FF6B4A] hover:bg-[#ea5838] disabled:opacity-50 text-white font-bold text-sm shadow-lg shadow-[#FF6B4A]/25 transition cursor-pointer"
              >
                {submitting ? 'Submitting Claim...' : `Submit Claim ($${totalClaimed.toFixed(2)})`}
              </button>
            </>
          )}
        </form>

        {/* Live EOB Reimbursement Calculator */}
        <div className="bg-gradient-to-br from-[#09323D] to-[#0F4C5C] text-white rounded-3xl p-6 sm:p-7 shadow-xl flex flex-col justify-between">
          <div>
            <div className="inline-flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-teal-200 mb-2">
              <Receipt className="w-4 h-4 text-[#FF6B4A]" />
              Live EOB Payout Estimator
            </div>
            <div className="text-3xl font-extrabold mb-1">
              ${estimatedReimbursement.toFixed(2)}
            </div>
            <div className="text-xs text-teal-100/80 mb-6">Estimated reimbursement payout</div>

            <div className="space-y-3 border-t border-white/15 pt-4 text-sm">
              <div className="flex justify-between">
                <span className="text-teal-100">Total Billed</span>
                <span className="font-bold">${totalClaimed.toFixed(2)}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-teal-100">Eligible Items</span>
                <span className="font-bold">${eligibleItemsTotal.toFixed(2)}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-teal-100">Policy Deductible</span>
                <span className="font-bold">-${eligibility?.deductible ?? 0}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-teal-100">Reimbursement Rate</span>
                <span className="font-bold">{eligibility?.reimbursementPct ?? 80}%</span>
              </div>
              <div className="flex justify-between">
                <span className="text-teal-100">Remaining Annual Limit</span>
                <span className="font-bold">
                  ${(eligibility?.remainingAnnualLimit ?? 0).toLocaleString()}
                </span>
              </div>
            </div>
          </div>

          <div className="mt-6 p-3.5 rounded-2xl bg-white/10 border border-white/15 text-xs text-teal-100">
            Turn on <strong>Adjuster Workbench Mode</strong> above to step submitted claims through Review &rarr; Approved / Partially Approved / Rejected for live demos.
          </div>
        </div>
      </div>

      {/* Claims List & Progress Tracker */}
      <div className="bg-white rounded-3xl border border-slate-200/90 p-6 shadow-sm space-y-4">
        <h2 className="text-lg font-extrabold text-slate-900">
          Claims Tracker ({claims.length})
        </h2>

        {claims.length === 0 ? (
          <div className="text-center py-10 bg-slate-50 rounded-2xl border border-dashed border-slate-200 text-sm text-slate-500">
            No claims submitted yet.
          </div>
        ) : (
          <div className="space-y-4">
            {claims.map((claim) => {
              const stepIdx = getStepIndex(claim.status);
              const isOpen = expandedClaim === claim.claimNumber;

              return (
                <div
                  key={claim.claimId}
                  className="rounded-2xl border border-slate-200 p-5 space-y-4 hover:border-[#0F4C5C]/40 transition"
                >
                  <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
                    <div>
                      <div className="flex flex-wrap items-center gap-2">
                        <span className="font-extrabold text-slate-900">{claim.claimNumber}</span>
                        <span className="text-xs font-bold text-[#0F4C5C]">
                          {claim.policyNumber} &bull; {claim.petName}
                        </span>
                        <span
                          className={`px-2.5 py-0.5 rounded-full text-[11px] font-bold ${
                            claim.status.includes('Approved')
                              ? 'bg-emerald-100 text-emerald-700'
                              : claim.status === 'Rejected'
                              ? 'bg-rose-100 text-rose-700'
                              : claim.status === 'More Information Required'
                              ? 'bg-amber-100 text-amber-800'
                              : 'bg-sky-100 text-sky-700'
                          }`}
                        >
                          {claim.status}
                        </span>
                      </div>
                      <div className="text-xs text-slate-600 mt-1">
                        <strong>{claim.clinic}</strong> &bull; {claim.diagnosis} &bull; Invoice{' '}
                        <strong>{claim.invoiceNumber}</strong> &bull; Treated{' '}
                        {new Date(claim.treatmentDate).toLocaleDateString()}
                      </div>
                    </div>

                    <div className="flex flex-wrap items-center gap-4">
                      <div className="text-right">
                        <div className="text-xs text-slate-500">
                          Claimed: <strong>${claim.claimedAmount.toFixed(2)}</strong>
                        </div>
                        <div className="text-sm font-extrabold text-emerald-700">
                          Approved: ${claim.approvedAmount.toFixed(2)}
                        </div>
                      </div>

                      <button
                        type="button"
                        onClick={() => setExpandedClaim(isOpen ? null : claim.claimNumber)}
                        className="px-3 py-1.5 rounded-xl border border-slate-200 hover:bg-slate-50 text-xs font-bold text-slate-700 cursor-pointer"
                      >
                        {isOpen ? 'Hide EOB & Timeline' : 'View EOB & Timeline'}
                      </button>
                    </div>
                  </div>

                  {/* 3-Step Visual Tracker */}
                  <div className="grid grid-cols-3 gap-2">
                    {CLAIM_STEPS.map((label, idx) => {
                      const active = idx <= stepIdx;
                      const finalLabel =
                        idx === 2 &&
                        (claim.status.includes('Approved') || claim.status === 'Rejected')
                          ? claim.status
                          : label;

                      return (
                        <div key={label} className="space-y-1">
                          <div
                            className={`h-1.5 rounded-full ${
                              claim.status === 'Rejected' && idx === 2
                                ? 'bg-rose-500'
                                : active
                                ? 'bg-emerald-500'
                                : 'bg-slate-200'
                            }`}
                          />
                          <div className="text-[11px] font-bold text-slate-600">{finalLabel}</div>
                        </div>
                      );
                    })}
                  </div>

                  {/* Adjuster Workbench Actions */}
                  {adjusterMode &&
                    !['Approved', 'Partially Approved', 'Rejected'].includes(claim.status) && (
                      <div className="flex flex-wrap items-center gap-2 pt-2 border-t border-slate-100">
                        <span className="text-[11px] font-extrabold uppercase tracking-wider text-slate-500 mr-2">
                          Adjuster Actions:
                        </span>
                        {(claim.status === 'Submitted' ||
                          claim.status === 'More Information Required') && (
                          <button
                            type="button"
                            onClick={() => handleAdjusterAction(claim.claimNumber, 'review')}
                            className="inline-flex items-center gap-1 px-3 py-1.5 rounded-lg bg-sky-600 hover:bg-sky-700 text-white text-xs font-bold cursor-pointer"
                          >
                            <FileCheck2 className="w-3.5 h-3.5" />
                            Move to Review
                          </button>
                        )}
                        {claim.status === 'Under Review' && (
                          <>
                            <button
                              type="button"
                              onClick={() => handleAdjusterAction(claim.claimNumber, 'approve')}
                              className="inline-flex items-center gap-1 px-3 py-1.5 rounded-lg bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold cursor-pointer"
                            >
                              <CheckCircle2 className="w-3.5 h-3.5" />
                              Approve Full
                            </button>
                            <button
                              type="button"
                              onClick={() => handleAdjusterAction(claim.claimNumber, 'partial')}
                              className="inline-flex items-center gap-1 px-3 py-1.5 rounded-lg bg-amber-500 hover:bg-amber-600 text-white text-xs font-bold cursor-pointer"
                            >
                              Partial Approve
                            </button>
                            <button
                              type="button"
                              onClick={() => handleAdjusterAction(claim.claimNumber, 'moreinfo')}
                              className="inline-flex items-center gap-1 px-3 py-1.5 rounded-lg bg-slate-700 hover:bg-slate-800 text-white text-xs font-bold cursor-pointer"
                            >
                              <HelpCircle className="w-3.5 h-3.5" />
                              Request Info
                            </button>
                            <button
                              type="button"
                              onClick={() => handleAdjusterAction(claim.claimNumber, 'reject')}
                              className="inline-flex items-center gap-1 px-3 py-1.5 rounded-lg bg-rose-600 hover:bg-rose-700 text-white text-xs font-bold cursor-pointer"
                            >
                              <XCircle className="w-3.5 h-3.5" />
                              Reject
                            </button>
                          </>
                        )}
                      </div>
                    )}

                  {/* Expanded EOB & Timeline */}
                  {isOpen && (
                    <div className="grid grid-cols-1 md:grid-cols-2 gap-4 pt-3 border-t border-slate-100 text-xs">
                      <div className="bg-slate-50 rounded-2xl p-4 space-y-2">
                        <div className="font-extrabold text-slate-900">Itemized Vet Charges</div>
                        {claim.items.length === 0 ? (
                          <div className="text-slate-500">{claim.treatmentDescription || 'Standard claim submission'}</div>
                        ) : (
                          claim.items.map((it, idx) => (
                            <div key={idx} className="flex justify-between">
                              <span>
                                {it.description}{' '}
                                <span className={it.eligible ? 'text-emerald-600' : 'text-rose-600'}>
                                  ({it.eligible ? 'Eligible' : 'Non-eligible'})
                                </span>
                              </span>
                              <span className="font-bold">${it.amount.toFixed(2)}</span>
                            </div>
                          ))
                        )}
                        {claim.documents.length > 0 && (
                          <div className="pt-2 border-t border-slate-200">
                            <div className="font-bold text-slate-700 mb-1">Attached Documents:</div>
                            {claim.documents.map((doc) => (
                              <div key={doc.documentId} className="text-slate-600">
                                &bull; {doc.fileName} ({doc.documentType})
                              </div>
                            ))}
                          </div>
                        )}
                      </div>

                      <div className="bg-slate-50 rounded-2xl p-4 space-y-2">
                        <div className="font-extrabold text-slate-900">Adjudication Timeline</div>
                        {claim.decisions.length === 0 ? (
                          <div className="text-slate-500">Awaiting initial review.</div>
                        ) : (
                          claim.decisions.map((dec) => (
                            <div
                              key={dec.decisionId}
                              className="p-2.5 rounded-xl bg-white border border-slate-200/70"
                            >
                              <div className="flex justify-between font-bold text-slate-900">
                                <span>{dec.decision}</span>
                                <span>{new Date(dec.decisionDate).toLocaleString()}</span>
                              </div>
                              <div className="text-slate-600 mt-0.5">{dec.reason}</div>
                            </div>
                          ))
                        )}
                      </div>
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        )}
      </div>
    </div>
  );
};
