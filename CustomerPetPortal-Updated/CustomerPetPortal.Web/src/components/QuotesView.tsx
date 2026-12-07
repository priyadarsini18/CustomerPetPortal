import React, { useEffect, useMemo, useState } from 'react';
import {
  AlertCircle,
  BadgeCheck,
  Calculator,
  CheckCircle2,
  RefreshCw,
  ShieldPlus,
  Sparkles,
  Trash2,
} from 'lucide-react';
import { portalApi } from '../api/client';
import type { PetDto, QuoteDto } from '../types/portal';
import { AnimatedPetAvatar } from './AnimatedPets';

interface QuotesViewProps {
  customerId: number;
  pets: PetDto[];
  quotes: QuoteDto[];
  initialPetId?: number | null;
  onRefresh: () => Promise<void>;
  onPolicyCreated: () => void;
}

export const QuotesView: React.FC<QuotesViewProps> = ({
  customerId,
  pets,
  quotes,
  initialPetId,
  onRefresh,
  onPolicyCreated,
}) => {
  const activePets = pets.filter((p) => p.isActive);
  const [selectedPetId, setSelectedPetId] = useState<number>(
    initialPetId || activePets[0]?.petId || 0
  );
  const [coverageType, setCoverageType] = useState('Comprehensive');
  const [annualLimit, setAnnualLimit] = useState(10000);
  const [deductible, setDeductible] = useState(250);
  const [reimbursementPct, setReimbursementPct] = useState(80);
  const [wellness, setWellness] = useState(true);
  const [paymentFrequency, setPaymentFrequency] = useState('Monthly');
  const [submitting, setSubmitting] = useState(false);
  const [actionBusyId, setActionBusyId] = useState<number | null>(null);
  const [message, setMessage] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);

  useEffect(() => {
    if (initialPetId) {
      setSelectedPetId(initialPetId);
    } else if (!selectedPetId && activePets[0]) {
      setSelectedPetId(activePets[0].petId);
    }
  }, [initialPetId, activePets, selectedPetId]);

  const selectedPet = activePets.find((p) => p.petId === selectedPetId) ?? activePets[0];

  // Mirror PremiumCalculatorService math for instant live Embrace-style slider preview
  const liveEstimate = useMemo(() => {
    const baseRate =
      coverageType === 'Accident Only' ? 25 : coverageType === 'Accident & Illness' ? 42 : 58;
    const limitFactor = annualLimit / 10000;
    const deductibleDiscount = Math.min(15, (deductible / 100) * 2);
    const reimbFactor = reimbursementPct / 80;
    const speciesAdj = selectedPet?.species.toLowerCase() === 'dog' ? 6 : 0;
    const base = Math.max(15, baseRate * limitFactor * reimbFactor - deductibleDiscount + speciesAdj);

    const age = Math.max(1, selectedPet?.ageInYears ?? 1);
    const ageAdj = age <= 3 ? 0 : age <= 7 ? 10 : age <= 11 ? 22 : 35;
    const wellnessAmt = wellness ? 15 : 0;
    const subTotal = base + ageAdj + wellnessAmt;

    let discountPct = paymentFrequency === 'Annual' ? 0.1 : 0;
    if (activePets.length > 1) discountPct += 0.05;
    const discount = subTotal * discountPct;
    const monthly = Math.max(0, subTotal - discount);
    return {
      monthly: Number(monthly.toFixed(2)),
      annual: Number((monthly * 12).toFixed(2)),
      discount: Number(discount.toFixed(2)),
    };
  }, [coverageType, annualLimit, deductible, reimbursementPct, wellness, paymentFrequency, selectedPet, activePets.length]);

  const handleCreateQuote = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedPet) {
      setMessage({ type: 'err', text: 'Please add an active pet first before generating a quote.' });
      return;
    }
    setSubmitting(true);
    setMessage(null);
    try {
      const created = await portalApi.createQuote({
        customerId,
        petId: selectedPet.petId,
        paymentFrequency,
        coverage: {
          coverageType,
          annualLimit,
          deductible,
          reimbursementPct,
          wellness,
        },
      });
      setMessage({
        type: 'ok',
        text: created.validationWarning
          ? `Quote ${created.quoteNumber} created (${created.validationWarning})`
          : `Quote ${created.quoteNumber} generated at $${created.finalPremium.toFixed(2)}/mo!`,
      });
      await onRefresh();
    } catch (err) {
      setMessage({ type: 'err', text: err instanceof Error ? err.message : 'Failed to create quote.' });
    } finally {
      setSubmitting(false);
    }
  };

  const handleApprove = async (quoteId: number, convertImmediately = false) => {
    setActionBusyId(quoteId);
    setMessage(null);
    try {
      const updated = await portalApi.approveQuote(quoteId, convertImmediately);
      setMessage({
        type: 'ok',
        text: convertImmediately
          ? `Quote ${updated.quoteNumber} approved and converted to an active Policy!`
          : `Quote ${updated.quoteNumber} is now Approved! You can convert it to a Policy anytime.`,
      });
      await onRefresh();
      if (convertImmediately) onPolicyCreated();
    } catch (err) {
      setMessage({ type: 'err', text: err instanceof Error ? err.message : 'Approval failed.' });
    } finally {
      setActionBusyId(null);
    }
  };

  const handleConvert = async (quoteId: number) => {
    setActionBusyId(quoteId);
    setMessage(null);
    try {
      const res = await portalApi.convertQuote(quoteId);
      setMessage({
        type: 'ok',
        text: `Converted ${res.quoteNumber} into active Policy ${res.policyNumber}!`,
      });
      await onRefresh();
      onPolicyCreated();
    } catch (err) {
      setMessage({ type: 'err', text: err instanceof Error ? err.message : 'Conversion failed.' });
    } finally {
      setActionBusyId(null);
    }
  };

  const handleRecalculate = async (quoteId: number) => {
    setActionBusyId(quoteId);
    setMessage(null);
    try {
      const res = await portalApi.recalculateQuote(quoteId);
      setMessage({ type: 'ok', text: `Recalculated ${res.quoteNumber}: $${res.finalPremium.toFixed(2)}/mo.` });
      await onRefresh();
    } catch (err) {
      setMessage({ type: 'err', text: err instanceof Error ? err.message : 'Recalculate failed.' });
    } finally {
      setActionBusyId(null);
    }
  };

  const handleCancel = async (quoteId: number) => {
    if (!confirm('Cancel this quote?')) return;
    setActionBusyId(quoteId);
    try {
      await portalApi.cancelQuote(quoteId);
      await onRefresh();
    } catch (err) {
      setMessage({ type: 'err', text: err instanceof Error ? err.message : 'Cancel failed.' });
    } finally {
      setActionBusyId(null);
    }
  };

  return (
    <div className="space-y-6 animate-slide-up">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-extrabold text-slate-900 flex items-center gap-2">
            <Calculator className="w-6 h-6 text-[#FF6B4A]" />
            Quotes &amp; Plan Customizer
          </h1>
          <p className="text-sm text-slate-500">
            Configure Embrace-style coverage limits, approve quotes, and convert directly into active policies.
          </p>
        </div>
      </div>

      {message && (
        <div
          className={`p-4 rounded-2xl border flex items-center gap-3 text-sm ${
            message.type === 'ok'
              ? 'bg-emerald-50 border-emerald-200 text-emerald-800'
              : 'bg-rose-50 border-rose-200 text-rose-800'
          }`}
        >
          {message.type === 'ok' ? (
            <CheckCircle2 className="w-5 h-5 text-emerald-600 shrink-0" />
          ) : (
            <AlertCircle className="w-5 h-5 text-rose-600 shrink-0" />
          )}
          <span>{message.text}</span>
        </div>
      )}

      {/* Embrace-Style Interactive Plan Configurator */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <form
          onSubmit={handleCreateQuote}
          className="lg:col-span-2 bg-white rounded-3xl border border-slate-200/90 p-6 sm:p-7 shadow-sm space-y-5"
        >
          <div className="flex items-center justify-between">
            <h2 className="text-lg font-extrabold text-slate-900">Customize Coverage Plan</h2>
            <span className="inline-flex items-center gap-1 px-2.5 py-1 rounded-full bg-teal-50 text-[#0F4C5C] text-xs font-bold">
              <Sparkles className="w-3.5 h-3.5" />
              {activePets.length > 1 ? '5% Multi-Pet Discount Applied' : 'Instant Pricing'}
            </span>
          </div>

          {/* Pet Selector */}
          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
              1. Choose Enrolled Pet
            </label>
            {activePets.length === 0 ? (
              <div className="p-4 rounded-2xl bg-amber-50 border border-amber-200 text-xs text-amber-800 font-medium">
                No active pets available. Please add a pet in the My Pets tab first.
              </div>
            ) : (
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                {activePets.map((pet) => (
                  <button
                    key={pet.petId}
                    type="button"
                    onClick={() => setSelectedPetId(pet.petId)}
                    className={`p-3 rounded-2xl border text-left flex items-center gap-3 transition cursor-pointer ${
                      selectedPet?.petId === pet.petId
                        ? 'border-[#0F4C5C] bg-[#0F4C5C]/5 ring-2 ring-[#0F4C5C]/15'
                        : 'border-slate-200 hover:bg-slate-50'
                    }`}
                  >
                    <AnimatedPetAvatar species={pet.species} size="sm" />
                    <div>
                      <div className="font-extrabold text-sm text-slate-900">{pet.petName}</div>
                      <div className="text-xs text-slate-500">
                        {pet.breed || pet.species} &bull; {pet.ageInYears} yrs
                      </div>
                    </div>
                  </button>
                ))}
              </div>
            )}
          </div>

          {/* Coverage Tier */}
          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
              2. Coverage Tier
            </label>
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
              {[
                { name: 'Comprehensive', desc: 'Accidents, illness, dental & hereditary' },
                { name: 'Accident & Illness', desc: 'Core medical & emergency care' },
                { name: 'Accident Only', desc: 'Injuries, fractures & emergencies' },
              ].map((tier) => (
                <button
                  key={tier.name}
                  type="button"
                  onClick={() => setCoverageType(tier.name)}
                  className={`p-3.5 rounded-2xl border text-left transition cursor-pointer ${
                    coverageType === tier.name
                      ? 'border-[#0F4C5C] bg-[#0F4C5C] text-white shadow-md'
                      : 'border-slate-200 bg-white hover:bg-slate-50 text-slate-800'
                  }`}
                >
                  <div className="text-sm font-extrabold">{tier.name}</div>
                  <div
                    className={`text-[11px] mt-1 ${
                      coverageType === tier.name ? 'text-teal-100' : 'text-slate-500'
                    }`}
                  >
                    {tier.desc}
                  </div>
                </button>
              ))}
            </div>
          </div>

          {/* Annual Limit, Deductible, Reimbursement */}
          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1.5">
                Annual Limit
              </label>
              <select
                value={annualLimit}
                onChange={(e) => setAnnualLimit(Number(e.target.value))}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50 font-semibold text-sm outline-none focus:border-[#0F4C5C]"
              >
                {[5000, 10000, 15000, 30000].map((v) => (
                  <option key={v} value={v}>
                    ${v.toLocaleString()}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1.5">
                Annual Deductible
              </label>
              <select
                value={deductible}
                onChange={(e) => setDeductible(Number(e.target.value))}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50 font-semibold text-sm outline-none focus:border-[#0F4C5C]"
              >
                {[100, 250, 500, 1000].map((v) => (
                  <option key={v} value={v}>
                    ${v}
                  </option>
                ))}
              </select>
            </div>
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1.5">
                Reimbursement %
              </label>
              <select
                value={reimbursementPct}
                onChange={(e) => setReimbursementPct(Number(e.target.value))}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50 font-semibold text-sm outline-none focus:border-[#0F4C5C]"
              >
                {[70, 80, 90].map((v) => (
                  <option key={v} value={v}>
                    {v}%
                  </option>
                ))}
              </select>
            </div>
          </div>

          {/* Wellness & Payment Frequency */}
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 pt-2 border-t border-slate-100">
            <label className="inline-flex items-center gap-3 cursor-pointer">
              <input
                type="checkbox"
                checked={wellness}
                onChange={(e) => setWellness(e.target.checked)}
                className="w-4 h-4 rounded accent-[#FF6B4A]"
              />
              <div>
                <div className="text-sm font-bold text-slate-900">Add Wellness Rewards (+$15/mo)</div>
                <div className="text-xs text-slate-500">Covers vaccines, exams, grooming &amp; dental</div>
              </div>
            </label>

            <div className="inline-flex rounded-xl bg-slate-100 p-1">
              {['Monthly', 'Annual'].map((freq) => (
                <button
                  key={freq}
                  type="button"
                  onClick={() => setPaymentFrequency(freq)}
                  className={`px-3 py-1.5 rounded-lg text-xs font-bold transition cursor-pointer ${
                    paymentFrequency === freq
                      ? 'bg-white text-[#0F4C5C] shadow-sm'
                      : 'text-slate-600'
                  }`}
                >
                  {freq === 'Annual' ? 'Annual (10% Off)' : 'Monthly'}
                </button>
              ))}
            </div>
          </div>

          <button
            type="submit"
            disabled={submitting || !selectedPet}
            className="w-full py-3.5 rounded-xl bg-[#FF6B4A] hover:bg-[#ea5838] disabled:opacity-50 text-white font-bold text-sm shadow-lg shadow-[#FF6B4A]/25 transition cursor-pointer"
          >
            {submitting ? 'Generating Quote...' : `Generate Quote for ${selectedPet?.petName ?? 'Pet'}`}
          </button>
        </form>

        {/* Live Quote Summary Card */}
        <div className="bg-gradient-to-br from-[#09323D] to-[#0F4C5C] text-white rounded-3xl p-6 sm:p-7 shadow-xl flex flex-col justify-between">
          <div>
            <div className="text-xs font-bold uppercase tracking-wider text-teal-200 mb-2">
              Estimated Premium Preview
            </div>
            <div className="flex items-baseline gap-1.5 mb-1">
              <span className="text-4xl font-extrabold">${liveEstimate.monthly.toFixed(2)}</span>
              <span className="text-sm text-teal-200">/ month</span>
            </div>
            <div className="text-xs text-teal-100/80 mb-6">
              Annual equivalent: <strong>${liveEstimate.annual.toFixed(2)}/yr</strong>
              {liveEstimate.discount > 0 && ` (Saving $${liveEstimate.discount.toFixed(2)}/mo)`}
            </div>

            <div className="space-y-3 border-t border-white/15 pt-4 text-sm">
              <div className="flex justify-between">
                <span className="text-teal-100">Plan Tier</span>
                <span className="font-bold">{coverageType}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-teal-100">Annual Max Limit</span>
                <span className="font-bold">${annualLimit.toLocaleString()}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-teal-100">Annual Deductible</span>
                <span className="font-bold">${deductible}</span>
              </div>
              <div className="flex justify-between">
                <span className="text-teal-100">Reimbursement</span>
                <span className="font-bold">{reimbursementPct}%</span>
              </div>
              <div className="flex justify-between">
                <span className="text-teal-100">Wellness Rewards</span>
                <span className="font-bold">{wellness ? 'Included' : 'Not Included'}</span>
              </div>
            </div>
          </div>

          <div className="mt-6 p-3.5 rounded-2xl bg-white/10 border border-white/15 text-xs text-teal-100">
            Quotes remain valid for 30 days. Approve any Active quote below to lock in pricing or convert it straight into an active policy.
          </div>
        </div>
      </div>

      {/* Quotes List & Approval Table */}
      <div className="bg-white rounded-3xl border border-slate-200/90 p-6 shadow-sm">
        <h2 className="text-lg font-extrabold text-slate-900 mb-4">
          Saved Quotes ({quotes.length})
        </h2>

        {quotes.length === 0 ? (
          <div className="text-center py-10 bg-slate-50 rounded-2xl border border-dashed border-slate-200 text-sm text-slate-500">
            No quotes yet. Use the Plan Customizer above to create your first quote!
          </div>
        ) : (
          <div className="space-y-4">
            {quotes.map((q) => {
              const isActionable = q.statusName === 'Active' || q.statusName === 'Approved';
              const busy = actionBusyId === q.quoteId;

              return (
                <div
                  key={q.quoteId}
                  className="rounded-2xl border border-slate-200 p-4 sm:p-5 flex flex-col lg:flex-row lg:items-center justify-between gap-4 hover:border-[#0F4C5C]/40 transition"
                >
                  <div className="flex items-start gap-4">
                    <AnimatedPetAvatar species={q.species} size="sm" />
                    <div>
                      <div className="flex flex-wrap items-center gap-2">
                        <span className="font-extrabold text-slate-900">{q.quoteNumber}</span>
                        <span className="text-sm font-bold text-[#0F4C5C]">&bull; {q.petName}</span>
                        <span
                          className={`px-2.5 py-0.5 rounded-full text-[11px] font-bold ${
                            q.statusName === 'Approved'
                              ? 'bg-emerald-100 text-emerald-700'
                              : q.statusName === 'Converted'
                              ? 'bg-teal-100 text-[#0F4C5C]'
                              : q.statusName === 'Cancelled' || q.statusName === 'Expired'
                              ? 'bg-slate-200 text-slate-600'
                              : 'bg-amber-100 text-amber-800'
                          }`}
                        >
                          {q.statusName}
                        </span>
                      </div>

                      <div className="text-xs text-slate-600 mt-1 flex flex-wrap gap-x-4 gap-y-1">
                        <span>
                          Plan: <strong>{q.coverage.coverageType}</strong>
                        </span>
                        <span>
                          Limit: <strong>${q.coverage.annualLimit.toLocaleString()}</strong>
                        </span>
                        <span>
                          Deductible: <strong>${q.coverage.deductible}</strong>
                        </span>
                        <span>
                          Reimbursement: <strong>{q.coverage.reimbursementPct}%</strong>
                        </span>
                        <span>
                          Expires: <strong>{new Date(q.expiryDate).toLocaleDateString()}</strong>
                        </span>
                      </div>
                    </div>
                  </div>

                  <div className="flex flex-wrap items-center justify-between lg:justify-end gap-3 pt-3 lg:pt-0 border-t lg:border-t-0 border-slate-100">
                    <div className="text-left lg:text-right mr-2">
                      <div className="text-lg font-extrabold text-slate-900">
                        ${q.finalPremium.toFixed(2)}
                        <span className="text-xs font-medium text-slate-500">/mo</span>
                      </div>
                      <div className="text-[11px] text-slate-500">
                        ${q.annualPremium.toFixed(2)}/yr ({q.paymentFrequency})
                      </div>
                    </div>

                    {q.statusName === 'Active' && (
                      <button
                        disabled={busy}
                        onClick={() => handleApprove(q.quoteId, false)}
                        className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 disabled:opacity-50 text-white text-xs font-bold cursor-pointer"
                      >
                        <BadgeCheck className="w-4 h-4" />
                        Approve Quote
                      </button>
                    )}

                    {isActionable && (
                      <button
                        disabled={busy}
                        onClick={() => handleConvert(q.quoteId)}
                        className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-xl bg-[#0F4C5C] hover:bg-[#09323D] disabled:opacity-50 text-white text-xs font-bold cursor-pointer"
                      >
                        <ShieldPlus className="w-4 h-4" />
                        Convert to Policy
                      </button>
                    )}

                    {q.statusName === 'Active' && (
                      <button
                        disabled={busy}
                        onClick={() => handleRecalculate(q.quoteId)}
                        title="Recalculate premium"
                        className="p-2 rounded-xl border border-slate-200 hover:bg-slate-50 text-slate-600 cursor-pointer"
                      >
                        <RefreshCw className="w-4 h-4" />
                      </button>
                    )}

                    {isActionable && (
                      <button
                        disabled={busy}
                        onClick={() => handleCancel(q.quoteId)}
                        title="Cancel quote"
                        className="p-2 rounded-xl border border-slate-200 hover:bg-rose-50 hover:border-rose-200 text-slate-500 hover:text-rose-600 cursor-pointer"
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    )}
                  </div>
                </div>
              );
            })}
          </div>
        )}
      </div>
    </div>
  );
};
