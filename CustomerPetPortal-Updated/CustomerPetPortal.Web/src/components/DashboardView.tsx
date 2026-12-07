import React from 'react';
import {
  AlertTriangle,
  ArrowUpRight,
  BadgeCheck,
  Calculator,
  CheckCircle2,
  ClipboardList,
  DollarSign,
  FilePlus2,
  Heart,
  PawPrint,
  Plus,
  Shield,
  Sparkles,
} from 'lucide-react';
import type { CustomerDashboardDto } from '../types/portal';
import { AnimatedPetAvatar, CoverageRing, HeroDogMascot } from './AnimatedPets';

export type PortalTab = 'dashboard' | 'pets' | 'quotes' | 'policies' | 'claims' | 'profile';

interface DashboardViewProps {
  dashboard: CustomerDashboardDto;
  onNavigate: (tab: PortalTab) => void;
  onApproveQuote: (quoteId: number) => Promise<void>;
}

export const DashboardView: React.FC<DashboardViewProps> = ({
  dashboard,
  onNavigate,
  onApproveQuote,
}) => {
  const firstName = dashboard.customerName.split(' ')[0] || 'Pet Parent';

  return (
    <div className="space-y-6 animate-slide-up">
      {/* Embrace Hero Banner */}
      <div className="relative overflow-hidden rounded-3xl bg-gradient-to-r from-[#09323D] via-[#0F4C5C] to-[#17687B] text-white p-6 sm:p-8 shadow-xl shadow-[#0F4C5C]/15">
        <div className="absolute right-0 top-0 w-72 h-72 rounded-full bg-[#FF6B4A]/15 blur-3xl pointer-events-none" />
        <div className="flex flex-col md:flex-row items-center justify-between gap-6 relative z-10">
          <div className="space-y-3 max-w-2xl">
            <div className="inline-flex items-center gap-2 px-3 py-1 rounded-full bg-white/10 border border-white/15 text-xs font-bold text-amber-200">
              <Sparkles className="w-3.5 h-3.5" />
              MyEmbrace Member Command Center
            </div>
            <h1 className="text-2xl sm:text-3xl font-extrabold tracking-tight">
              Welcome back, {firstName}! Your pack is looking great.
            </h1>
            <p className="text-teal-100/90 text-sm sm:text-base">
              You have <strong>{dashboard.petsCount}</strong> active{' '}
              {dashboard.petsCount === 1 ? 'pet' : 'pets'},{' '}
              <strong>{dashboard.activePoliciesCount}</strong> active{' '}
              {dashboard.activePoliciesCount === 1 ? 'policy' : 'policies'}, and{' '}
              <strong>${dashboard.totalAnnualCoverage.toLocaleString()}</strong> in total annual protection.
            </p>
            <div className="flex flex-wrap gap-3 pt-2">
              <button
                onClick={() => onNavigate('pets')}
                className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl bg-white text-[#0F4C5C] font-bold text-xs sm:text-sm hover:bg-teal-50 transition shadow-sm cursor-pointer"
              >
                <Plus className="w-4 h-4" />
                Add / Manage Pets
              </button>
              <button
                onClick={() => onNavigate('quotes')}
                className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl bg-[#FF6B4A] hover:bg-[#ea5838] text-white font-bold text-xs sm:text-sm transition shadow-md shadow-[#FF6B4A]/30 cursor-pointer"
              >
                <Calculator className="w-4 h-4" />
                Get &amp; Approve Quote
              </button>
              <button
                onClick={() => onNavigate('claims')}
                className="inline-flex items-center gap-2 px-4 py-2.5 rounded-xl bg-white/15 hover:bg-white/25 border border-white/20 text-white font-bold text-xs sm:text-sm transition cursor-pointer"
              >
                <FilePlus2 className="w-4 h-4" />
                Submit Vet Claim
              </button>
            </div>
          </div>

          <div className="shrink-0">
            <HeroDogMascot className="w-40 h-40 sm:w-44 sm:h-44" mood="happy" />
          </div>
        </div>
      </div>

      {/* Notifications / Alerts */}
      {dashboard.notifications.length > 0 && (
        <div className="rounded-2xl bg-amber-50 border border-amber-200/80 p-4 flex flex-col gap-2">
          <div className="flex items-center gap-2 text-amber-900 font-bold text-sm">
            <AlertTriangle className="w-4 h-4 text-amber-600" />
            Action Items &amp; Reminders
          </div>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-2">
            {dashboard.notifications.map((note, idx) => (
              <div
                key={idx}
                className="text-xs text-amber-800 bg-white/70 rounded-xl px-3 py-2 border border-amber-200/50"
              >
                {note}
              </div>
            ))}
          </div>
        </div>
      )}

      {/* KPI Grid */}
      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
        <div
          onClick={() => onNavigate('pets')}
          className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-sm hover:shadow-md transition cursor-pointer group"
        >
          <div className="flex items-center justify-between mb-3">
            <div className="w-10 h-10 rounded-xl bg-teal-50 text-[#0F4C5C] flex items-center justify-center">
              <PawPrint className="w-5 h-5" />
            </div>
            <ArrowUpRight className="w-4 h-4 text-slate-300 group-hover:text-[#0F4C5C] transition" />
          </div>
          <div className="text-2xl font-extrabold text-slate-900">{dashboard.petsCount}</div>
          <div className="text-xs font-semibold text-slate-500 mt-0.5">Active Enrolled Pets</div>
        </div>

        <div
          onClick={() => onNavigate('policies')}
          className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-sm hover:shadow-md transition cursor-pointer group"
        >
          <div className="flex items-center justify-between mb-3">
            <div className="w-10 h-10 rounded-xl bg-emerald-50 text-emerald-700 flex items-center justify-center">
              <Shield className="w-5 h-5" />
            </div>
            <ArrowUpRight className="w-4 h-4 text-slate-300 group-hover:text-emerald-700 transition" />
          </div>
          <div className="text-2xl font-extrabold text-slate-900">{dashboard.activePoliciesCount}</div>
          <div className="text-xs font-semibold text-slate-500 mt-0.5">
            Active Policies ({dashboard.expiringSoonPoliciesCount} expiring soon)
          </div>
        </div>

        <div
          onClick={() => onNavigate('claims')}
          className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-sm hover:shadow-md transition cursor-pointer group"
        >
          <div className="flex items-center justify-between mb-3">
            <div className="w-10 h-10 rounded-xl bg-orange-50 text-[#FF6B4A] flex items-center justify-center">
              <ClipboardList className="w-5 h-5" />
            </div>
            <ArrowUpRight className="w-4 h-4 text-slate-300 group-hover:text-[#FF6B4A] transition" />
          </div>
          <div className="text-2xl font-extrabold text-slate-900">{dashboard.openClaimsCount}</div>
          <div className="text-xs font-semibold text-slate-500 mt-0.5">Open Claims In Progress</div>
        </div>

        <div
          onClick={() => onNavigate('quotes')}
          className="bg-white rounded-2xl border border-slate-200/90 p-5 shadow-sm hover:shadow-md transition cursor-pointer group"
        >
          <div className="flex items-center justify-between mb-3">
            <div className="w-10 h-10 rounded-xl bg-amber-50 text-amber-600 flex items-center justify-center">
              <DollarSign className="w-5 h-5" />
            </div>
            <ArrowUpRight className="w-4 h-4 text-slate-300 group-hover:text-amber-600 transition" />
          </div>
          <div className="text-2xl font-extrabold text-slate-900">
            ${dashboard.totalApprovedReimbursements.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 })}
          </div>
          <div className="text-xs font-semibold text-slate-500 mt-0.5">
            Total Reimbursed &bull; {dashboard.pendingQuotesCount} Pending Quotes
          </div>
        </div>
      </div>

      {/* Pack & Coverage Cards */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        {/* Enrolled Pets + Policy Coverage Rings */}
        <div className="lg:col-span-2 bg-white rounded-3xl border border-slate-200/90 p-6 shadow-sm">
          <div className="flex items-center justify-between mb-5">
            <div>
              <h2 className="text-lg font-extrabold text-slate-900 flex items-center gap-2">
                <Heart className="w-5 h-5 text-[#FF6B4A]" />
                Your Pack &amp; Annual Limit Tracker
              </h2>
              <p className="text-xs text-slate-500">Live coverage utilization synced from Supabase</p>
            </div>
            <button
              onClick={() => onNavigate('pets')}
              className="text-xs font-bold text-[#0F4C5C] hover:underline cursor-pointer"
            >
              Manage Pets →
            </button>
          </div>

          {dashboard.pets.length === 0 ? (
            <div className="text-center py-10 bg-slate-50 rounded-2xl border border-dashed border-slate-200">
              <p className="text-sm font-semibold text-slate-600 mb-3">No pets enrolled yet.</p>
              <button
                onClick={() => onNavigate('pets')}
                className="px-4 py-2 rounded-xl bg-[#0F4C5C] text-white text-xs font-bold cursor-pointer"
              >
                + Add Your First Pet
              </button>
            </div>
          ) : (
            <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
              {dashboard.pets.map((pet) => {
                const pol = dashboard.policies.find(
                  (p) => p.petId === pet.petId && (p.status === 'Active' || p.status === 'Expiring Soon')
                ) || dashboard.policies.find((p) => p.petId === pet.petId);

                return (
                  <div
                    key={pet.petId}
                    className="rounded-2xl border border-slate-200 p-4 flex items-center justify-between gap-3 hover:border-[#0F4C5C]/40 transition bg-gradient-to-br from-white to-slate-50/70"
                  >
                    <div className="flex items-center gap-3.5 min-w-0">
                      <AnimatedPetAvatar species={pet.species} size="md" />
                      <div className="min-w-0">
                        <div className="flex items-center gap-2">
                          <h3 className="font-extrabold text-slate-900 truncate">{pet.petName}</h3>
                          <span
                            className={`px-2 py-0.5 rounded-full text-[10px] font-bold ${
                              pet.isActive
                                ? 'bg-emerald-100 text-emerald-700'
                                : 'bg-slate-200 text-slate-600'
                            }`}
                          >
                            {pet.isActive ? 'Active' : 'Inactive'}
                          </span>
                        </div>
                        <p className="text-xs text-slate-500 truncate">
                          {pet.breed || pet.species} &bull; {pet.ageInYears} yrs
                        </p>
                        {pol ? (
                          <div className="mt-1.5 text-[11px] font-semibold text-[#0F4C5C]">
                            {pol.policyNumber} &bull; {pol.reimbursementPct}% Reimb.
                          </div>
                        ) : (
                          <button
                            onClick={() => onNavigate('quotes')}
                            className="mt-1.5 text-[11px] font-bold text-[#FF6B4A] hover:underline cursor-pointer"
                          >
                            Get Quote Coverage →
                          </button>
                        )}
                      </div>
                    </div>

                    {pol && (
                      <CoverageRing
                        used={pol.usedAnnualLimit}
                        total={pol.annualLimit}
                        label="Left"
                      />
                    )}
                  </div>
                );
              })}
            </div>
          )}
        </div>

        {/* Quotes Ready to Approve */}
        <div className="bg-white rounded-3xl border border-slate-200/90 p-6 shadow-sm flex flex-col">
          <div className="flex items-center justify-between mb-4">
            <div>
              <h2 className="text-lg font-extrabold text-slate-900">Quotes Pipeline</h2>
              <p className="text-xs text-slate-500">Approve &amp; convert to policy</p>
            </div>
            <button
              onClick={() => onNavigate('quotes')}
              className="text-xs font-bold text-[#0F4C5C] hover:underline cursor-pointer"
            >
              View All →
            </button>
          </div>

          <div className="space-y-3 flex-1">
            {dashboard.quotes.slice(0, 4).length === 0 ? (
              <div className="text-center py-8 bg-slate-50 rounded-2xl border border-dashed border-slate-200">
                <p className="text-xs text-slate-500 mb-3">No quotes generated yet.</p>
                <button
                  onClick={() => onNavigate('quotes')}
                  className="px-3.5 py-2 rounded-xl bg-[#FF6B4A] text-white text-xs font-bold cursor-pointer"
                >
                  Create Instant Quote
                </button>
              </div>
            ) : (
              dashboard.quotes.slice(0, 4).map((q) => (
                <div
                  key={q.quoteId}
                  className="rounded-2xl border border-slate-200 p-3.5 flex items-center justify-between gap-2"
                >
                  <div className="min-w-0">
                    <div className="flex items-center gap-2">
                      <span className="text-xs font-extrabold text-slate-900 truncate">
                        {q.petName}
                      </span>
                      <span
                        className={`px-2 py-0.5 rounded-full text-[10px] font-bold ${
                          q.statusName === 'Approved'
                            ? 'bg-emerald-100 text-emerald-700'
                            : q.statusName === 'Converted'
                            ? 'bg-teal-100 text-[#0F4C5C]'
                            : 'bg-amber-100 text-amber-800'
                        }`}
                      >
                        {q.statusName}
                      </span>
                    </div>
                    <div className="text-[11px] text-slate-500 mt-0.5">
                      {q.coverage.coverageType} &bull; ${q.finalPremium.toFixed(2)}/mo
                    </div>
                  </div>
                  {q.statusName === 'Active' && (
                    <button
                      onClick={() => onApproveQuote(q.quoteId)}
                      className="shrink-0 inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg bg-[#0F4C5C] hover:bg-[#09323D] text-white text-[11px] font-bold cursor-pointer"
                    >
                      <BadgeCheck className="w-3.5 h-3.5" />
                      Approve
                    </button>
                  )}
                </div>
              ))
            )}
          </div>
        </div>
      </div>

      {/* Recent Claims Table */}
      <div className="bg-white rounded-3xl border border-slate-200/90 p-6 shadow-sm">
        <div className="flex items-center justify-between mb-4">
          <div>
            <h2 className="text-lg font-extrabold text-slate-900">Recent Veterinary Claims</h2>
            <p className="text-xs text-slate-500">Live status &amp; payout progress</p>
          </div>
          <button
            onClick={() => onNavigate('claims')}
            className="text-xs font-bold text-[#FF6B4A] hover:underline cursor-pointer"
          >
            Submit / Track Claims →
          </button>
        </div>

        {dashboard.recentClaims.length === 0 ? (
          <div className="text-center py-8 bg-slate-50 rounded-2xl border border-dashed border-slate-200 text-xs text-slate-500">
            No claims submitted yet. When your pet visits the vet, submit an invoice in seconds!
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead>
                <tr className="border-b border-slate-200 text-[11px] uppercase tracking-wider text-slate-500">
                  <th className="pb-3 font-bold">Claim #</th>
                  <th className="pb-3 font-bold">Pet</th>
                  <th className="pb-3 font-bold">Clinic / Diagnosis</th>
                  <th className="pb-3 font-bold">Treatment Date</th>
                  <th className="pb-3 font-bold text-right">Claimed</th>
                  <th className="pb-3 font-bold text-right">Approved</th>
                  <th className="pb-3 font-bold text-right">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {dashboard.recentClaims.map((claim) => (
                  <tr key={claim.claimId} className="hover:bg-slate-50/70">
                    <td className="py-3 font-bold text-[#0F4C5C]">{claim.claimNumber}</td>
                    <td className="py-3 font-semibold text-slate-800">{claim.petName}</td>
                    <td className="py-3 text-xs text-slate-600">
                      <div className="font-semibold text-slate-800">{claim.clinic}</div>
                      <div>{claim.diagnosis}</div>
                    </td>
                    <td className="py-3 text-xs text-slate-500">
                      {new Date(claim.treatmentDate).toLocaleDateString()}
                    </td>
                    <td className="py-3 text-right font-semibold">${claim.claimedAmount.toFixed(2)}</td>
                    <td className="py-3 text-right font-bold text-emerald-700">
                      ${claim.approvedAmount.toFixed(2)}
                    </td>
                    <td className="py-3 text-right">
                      <span
                        className={`inline-flex items-center gap-1 px-2.5 py-1 rounded-full text-[11px] font-bold ${
                          claim.status.includes('Approved')
                            ? 'bg-emerald-100 text-emerald-700'
                            : claim.status === 'Rejected'
                            ? 'bg-rose-100 text-rose-700'
                            : 'bg-sky-100 text-sky-700'
                        }`}
                      >
                        <CheckCircle2 className="w-3 h-3" />
                        {claim.status}
                      </span>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
};
