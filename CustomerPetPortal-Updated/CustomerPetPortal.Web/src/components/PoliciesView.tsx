import React, { useState } from 'react';
import {
  Calendar,
  CreditCard,
  Download,
  FileText,
  RefreshCw,
  Shield,
  ShieldAlert,
  X,
} from 'lucide-react';
import { portalApi } from '../api/client';
import type { CustomerPolicySummaryDto, PolicyDto } from '../types/portal';
import { AnimatedPetAvatar, CoverageRing } from './AnimatedPets';

interface PoliciesViewProps {
  customerId: number;
  customerName: string;
  policies: CustomerPolicySummaryDto[];
  onRefresh: () => Promise<void>;
  onStartClaimForPolicy: (policyNumber: string) => void;
}

export const PoliciesView: React.FC<PoliciesViewProps> = ({
  customerName,
  policies,
  onRefresh,
  onStartClaimForPolicy,
}) => {
  const [selectedPolicy, setSelectedPolicy] = useState<PolicyDto | null>(null);
  const [loadingDetail, setLoadingDetail] = useState(false);
  const [statusFilter, setStatusFilter] = useState('All');
  const [actionMsg, setActionMsg] = useState<string | null>(null);

  const openDetails = async (policyNumber: string) => {
    setLoadingDetail(true);
    setActionMsg(null);
    try {
      const detail = await portalApi.getPolicyDetails(policyNumber);
      setSelectedPolicy(detail);
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Unable to load policy details.');
    } finally {
      setLoadingDetail(false);
    }
  };

  const handleRenew = async (policyNumber: string) => {
    try {
      const updated = await portalApi.renewPolicy(policyNumber, 'Renewed from Customer Portal');
      setSelectedPolicy(updated);
      setActionMsg(`Policy ${policyNumber} renewed through ${new Date(updated.endDate).toLocaleDateString()}.`);
      await onRefresh();
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Unable to renew policy.');
    }
  };

  const handleCancel = async (policyNumber: string) => {
    const reason = prompt('Please enter cancellation reason:', 'Customer requested cancellation');
    if (!reason) return;
    try {
      const updated = await portalApi.cancelPolicy(policyNumber, reason);
      setSelectedPolicy(updated);
      setActionMsg(`Policy ${policyNumber} has been cancelled.`);
      await onRefresh();
    } catch (err) {
      alert(err instanceof Error ? err.message : 'Unable to cancel policy.');
    }
  };

  const filtered = policies.filter((p) =>
    statusFilter === 'All' ? true : p.status.toLowerCase() === statusFilter.toLowerCase()
  );

  return (
    <div className="space-y-6 animate-slide-up">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-extrabold text-slate-900 flex items-center gap-2">
            <Shield className="w-6 h-6 text-[#0F4C5C]" />
            Active &amp; Historical Policies
          </h1>
          <p className="text-sm text-slate-500">
            Real-time policy terms, annual limits, and transaction logs synced directly from Supabase.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          <div className="bg-white border border-slate-200 rounded-xl p-1 inline-flex">
            {['All', 'Active', 'Expiring Soon', 'Cancelled'].map((st) => (
              <button
                key={st}
                onClick={() => setStatusFilter(st)}
                className={`px-3 py-1.5 rounded-lg text-xs font-bold transition cursor-pointer ${
                  statusFilter === st ? 'bg-[#0F4C5C] text-white' : 'text-slate-600'
                }`}
              >
                {st}
              </button>
            ))}
          </div>

          <a
            href={portalApi.exportExcelUrl('policies')}
            className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl border border-slate-200 bg-white hover:bg-slate-50 text-slate-700 font-bold text-xs"
          >
            <Download className="w-4 h-4" />
            Export Excel
          </a>
        </div>
      </div>

      {filtered.length === 0 ? (
        <div className="bg-white rounded-3xl border border-dashed border-slate-300 p-12 text-center text-slate-500 text-sm">
          No policies match this filter. Approve and convert a quote in the Quotes tab to issue a new policy!
        </div>
      ) : (
        <div className="grid grid-cols-1 xl:grid-cols-2 gap-5">
          {filtered.map((pol) => (
            <div
              key={pol.policyId}
              className="bg-white rounded-3xl border border-slate-200/90 p-6 shadow-sm hover:shadow-lg transition flex flex-col justify-between gap-5"
            >
              <div className="flex items-start justify-between gap-4">
                <div className="flex items-center gap-4">
                  <AnimatedPetAvatar species={pol.species} size="md" />
                  <div>
                    <div className="flex flex-wrap items-center gap-2">
                      <h3 className="text-lg font-extrabold text-slate-900">{pol.policyNumber}</h3>
                      <span
                        className={`px-2.5 py-0.5 rounded-full text-[11px] font-bold ${
                          pol.status === 'Active'
                            ? 'bg-emerald-100 text-emerald-700'
                            : pol.status === 'Expiring Soon'
                            ? 'bg-amber-100 text-amber-800'
                            : pol.status === 'Cancelled'
                            ? 'bg-rose-100 text-rose-700'
                            : 'bg-slate-100 text-slate-700'
                        }`}
                      >
                        {pol.status}
                      </span>
                    </div>
                    <p className="text-sm font-bold text-[#0F4C5C]">
                      {pol.petName} ({pol.breed || pol.species || 'Pet'})
                    </p>
                    <p className="text-xs text-slate-500 mt-0.5">
                      {pol.coverageType} &bull; {pol.paymentFrequency} (${pol.premium.toFixed(2)})
                    </p>
                  </div>
                </div>

                <CoverageRing used={pol.usedAnnualLimit} total={pol.annualLimit} label="Remaining" />
              </div>

              <div className="grid grid-cols-3 gap-3 bg-slate-50 rounded-2xl p-3.5 border border-slate-100 text-xs">
                <div>
                  <div className="text-slate-500">Annual Limit</div>
                  <div className="font-extrabold text-slate-900">${pol.annualLimit.toLocaleString()}</div>
                  <div className="text-[11px] text-emerald-700 font-semibold">
                    ${pol.remainingAnnualLimit.toLocaleString()} left
                  </div>
                </div>
                <div>
                  <div className="text-slate-500">Deductible</div>
                  <div className="font-extrabold text-slate-900">${pol.deductible}</div>
                </div>
                <div>
                  <div className="text-slate-500">Reimbursement</div>
                  <div className="font-extrabold text-slate-900">{pol.reimbursementPct}%</div>
                </div>
              </div>

              <div className="flex flex-wrap items-center justify-between gap-3 pt-2 border-t border-slate-100">
                <div className="flex items-center gap-2 text-xs text-slate-500">
                  <Calendar className="w-4 h-4 text-[#0F4C5C]" />
                  <span>
                    {new Date(pol.effectiveDate).toLocaleDateString()} &rarr;{' '}
                    {new Date(pol.expiryDate).toLocaleDateString()}
                  </span>
                </div>

                <div className="flex items-center gap-2">
                  <button
                    onClick={() => openDetails(pol.policyNumber)}
                    className="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl border border-slate-200 hover:bg-slate-50 text-xs font-bold text-slate-700 cursor-pointer"
                  >
                    <FileText className="w-3.5 h-3.5" />
                    ID Card &amp; History
                  </button>
                  {(pol.status === 'Active' || pol.status === 'Expiring Soon') && (
                    <button
                      onClick={() => onStartClaimForPolicy(pol.policyNumber)}
                      className="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl bg-[#FF6B4A] hover:bg-[#ea5838] text-white text-xs font-bold cursor-pointer"
                    >
                      Submit Claim
                    </button>
                  )}
                </div>
              </div>
            </div>
          ))}
        </div>
      )}

      {/* Policy Details & Embrace Digital ID Card Modal */}
      {(selectedPolicy || loadingDetail) && (
        <div className="fixed inset-0 z-50 bg-slate-900/50 backdrop-blur-sm flex items-center justify-center p-4">
          <div className="bg-white rounded-3xl border border-slate-200 shadow-2xl w-full max-w-2xl max-h-[90vh] overflow-y-auto p-6 sm:p-8 animate-slide-up">
            {loadingDetail || !selectedPolicy ? (
              <div className="py-16 text-center text-sm text-slate-500">Loading policy details...</div>
            ) : (
              <div className="space-y-6">
                <div className="flex items-center justify-between">
                  <h2 className="text-xl font-extrabold text-slate-900">
                    Policy {selectedPolicy.policyNumber}
                  </h2>
                  <button
                    onClick={() => setSelectedPolicy(null)}
                    className="p-2 rounded-xl hover:bg-slate-100 text-slate-500 cursor-pointer"
                  >
                    <X className="w-5 h-5" />
                  </button>
                </div>

                {actionMsg && (
                  <div className="p-3 rounded-xl bg-emerald-50 border border-emerald-200 text-emerald-800 text-xs font-semibold">
                    {actionMsg}
                  </div>
                )}

                {/* Digital Pet Insurance ID Card */}
                <div className="rounded-2xl bg-gradient-to-br from-[#09323D] via-[#0F4C5C] to-[#1A6F82] text-white p-6 shadow-lg">
                  <div className="flex items-center justify-between mb-4">
                    <div className="flex items-center gap-2">
                      <CreditCard className="w-5 h-5 text-[#FF6B4A]" />
                      <span className="font-extrabold tracking-wide text-sm">
                        PAWSHIELD EMBRACE MEMBER ID CARD
                      </span>
                    </div>
                    <span className="px-2.5 py-0.5 rounded-full bg-white/15 text-xs font-bold">
                      {selectedPolicy.status}
                    </span>
                  </div>
                  <div className="grid grid-cols-2 sm:grid-cols-4 gap-4 text-xs">
                    <div>
                      <div className="text-teal-200">Policyholder</div>
                      <div className="font-bold text-sm">{selectedPolicy.customerName || customerName}</div>
                    </div>
                    <div>
                      <div className="text-teal-200">Insured Pet</div>
                      <div className="font-bold text-sm">
                        {selectedPolicy.petName} ({selectedPolicy.species})
                      </div>
                    </div>
                    <div>
                      <div className="text-teal-200">Policy Number</div>
                      <div className="font-bold text-sm">{selectedPolicy.policyNumber}</div>
                    </div>
                    <div>
                      <div className="text-teal-200">Term Dates</div>
                      <div className="font-bold">
                        {new Date(selectedPolicy.startDate).toLocaleDateString()} -{' '}
                        {new Date(selectedPolicy.endDate).toLocaleDateString()}
                      </div>
                    </div>
                  </div>
                </div>

                {/* Transactions History */}
                <div>
                  <h3 className="text-sm font-extrabold text-slate-900 mb-2">
                    Policy Transactions ({selectedPolicy.transactions.length})
                  </h3>
                  <div className="space-y-2">
                    {selectedPolicy.transactions.length === 0 ? (
                      <div className="text-xs text-slate-500">No transaction records logged.</div>
                    ) : (
                      selectedPolicy.transactions.map((t) => (
                        <div
                          key={t.transactionId}
                          className="p-3 rounded-xl bg-slate-50 border border-slate-100 flex items-center justify-between text-xs"
                        >
                          <div>
                            <span className="font-bold text-[#0F4C5C]">{t.transactionType}</span>
                            <span className="text-slate-600 ml-2">{t.notes}</span>
                          </div>
                          <span className="text-slate-500">
                            {new Date(t.effectiveDate).toLocaleDateString()}
                          </span>
                        </div>
                      ))
                    )}
                  </div>
                </div>

                {/* Actions */}
                <div className="flex flex-wrap items-center justify-between gap-3 pt-4 border-t border-slate-100">
                  <div className="flex gap-2">
                    {selectedPolicy.status === 'Expiring Soon' && (
                      <button
                        onClick={() => handleRenew(selectedPolicy.policyNumber)}
                        className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold cursor-pointer"
                      >
                        <RefreshCw className="w-3.5 h-3.5" />
                        Renew Policy
                      </button>
                    )}
                    {selectedPolicy.status !== 'Cancelled' && (
                      <button
                        onClick={() => handleCancel(selectedPolicy.policyNumber)}
                        className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl border border-rose-200 text-rose-700 hover:bg-rose-50 text-xs font-bold cursor-pointer"
                      >
                        <ShieldAlert className="w-3.5 h-3.5" />
                        Cancel Policy
                      </button>
                    )}
                  </div>

                  <button
                    onClick={() => setSelectedPolicy(null)}
                    className="px-4 py-2 rounded-xl bg-[#0F4C5C] text-white text-xs font-bold cursor-pointer"
                  >
                    Close
                  </button>
                </div>
              </div>
            )}
          </div>
        </div>
      )}
    </div>
  );
};
