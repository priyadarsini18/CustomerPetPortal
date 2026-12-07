import React, { useEffect, useState } from 'react';
import {
  AlertCircle,
  CheckCircle2,
  Database,
  Download,
  Mail,
  MapPin,
  Phone,
  Save,
  UserCheck,
} from 'lucide-react';
import { portalApi } from '../api/client';
import type { CustomerDto, DbHealthDto } from '../types/portal';

interface ProfileViewProps {
  customer: CustomerDto;
  onUpdated: (updated: CustomerDto) => void;
}

export const ProfileView: React.FC<ProfileViewProps> = ({ customer, onUpdated }) => {
  const [form, setForm] = useState({
    firstName: customer.firstName,
    lastName: customer.lastName,
    phone: customer.phone,
    communicationPreference: customer.communicationPreference || 'Email',
    addressLine1: customer.addressLine1,
    city: customer.city,
    state: customer.state,
    zipCode: customer.zipCode,
  });
  const [saving, setSaving] = useState(false);
  const [msg, setMsg] = useState<{ type: 'ok' | 'err'; text: string } | null>(null);
  const [dbHealth, setDbHealth] = useState<DbHealthDto | null>(null);

  useEffect(() => {
    setForm({
      firstName: customer.firstName,
      lastName: customer.lastName,
      phone: customer.phone,
      communicationPreference: customer.communicationPreference || 'Email',
      addressLine1: customer.addressLine1,
      city: customer.city,
      state: customer.state,
      zipCode: customer.zipCode,
    });
  }, [customer]);

  useEffect(() => {
    portalApi.checkDb().then(setDbHealth).catch(() => setDbHealth(null));
  }, []);

  const handleSave = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setMsg(null);
    try {
      const updated = await portalApi.updateProfile(customer.customerId, form);
      onUpdated(updated);
      setMsg({ type: 'ok', text: 'Profile changes saved to Supabase!' });
    } catch (err) {
      setMsg({ type: 'err', text: err instanceof Error ? err.message : 'Unable to save profile.' });
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="space-y-6 animate-slide-up">
      <div>
        <h1 className="text-2xl font-extrabold text-slate-900 flex items-center gap-2">
          <UserCheck className="w-6 h-6 text-[#0F4C5C]" />
          Account Profile &amp; Preferences
        </h1>
        <p className="text-sm text-slate-500">
          Update your contact information, mailing address, and notification channels.
        </p>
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

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <form
          onSubmit={handleSave}
          className="lg:col-span-2 bg-white rounded-3xl border border-slate-200/90 p-6 sm:p-8 shadow-sm space-y-5"
        >
          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                First Name
              </label>
              <input
                type="text"
                required
                value={form.firstName}
                onChange={(e) => setForm({ ...form, firstName: e.target.value })}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
              />
            </div>
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                Last Name
              </label>
              <input
                type="text"
                required
                value={form.lastName}
                onChange={(e) => setForm({ ...form, lastName: e.target.value })}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
              />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                Registered Email (Read-Only)
              </label>
              <div className="relative">
                <Mail className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
                <input
                  type="email"
                  disabled
                  value={customer.email}
                  className="w-full pl-10 pr-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-100 text-slate-500 text-sm"
                />
              </div>
            </div>
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                Phone Number
              </label>
              <div className="relative">
                <Phone className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
                <input
                  type="tel"
                  required
                  value={form.phone}
                  onChange={(e) => setForm({ ...form, phone: e.target.value })}
                  className="w-full pl-10 pr-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                />
              </div>
            </div>
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
              Street Address
            </label>
            <div className="relative">
              <MapPin className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                required
                value={form.addressLine1}
                onChange={(e) => setForm({ ...form, addressLine1: e.target.value })}
                className="w-full pl-10 pr-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
              />
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                City
              </label>
              <input
                type="text"
                required
                value={form.city}
                onChange={(e) => setForm({ ...form, city: e.target.value })}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
              />
            </div>
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                State
              </label>
              <input
                type="text"
                required
                value={form.state}
                onChange={(e) => setForm({ ...form, state: e.target.value })}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
              />
            </div>
            <div>
              <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                Zip Code
              </label>
              <input
                type="text"
                required
                value={form.zipCode}
                onChange={(e) => setForm({ ...form, zipCode: e.target.value })}
                className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
              />
            </div>
          </div>

          <div>
            <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-2">
              Communication Preference
            </label>
            <div className="grid grid-cols-3 gap-3">
              {['Email', 'SMS', 'Phone'].map((pref) => (
                <button
                  key={pref}
                  type="button"
                  onClick={() => setForm({ ...form, communicationPreference: pref })}
                  className={`py-2.5 rounded-xl text-xs font-bold border transition cursor-pointer ${
                    form.communicationPreference === pref
                      ? 'bg-[#0F4C5C] border-[#0F4C5C] text-white'
                      : 'border-slate-200 text-slate-600 hover:bg-slate-50'
                  }`}
                >
                  {pref}
                </button>
              ))}
            </div>
          </div>

          <button
            type="submit"
            disabled={saving}
            className="inline-flex items-center gap-2 px-6 py-3 rounded-xl bg-[#0F4C5C] hover:bg-[#09323D] disabled:opacity-60 text-white font-bold text-sm shadow-md shadow-[#0F4C5C]/25 cursor-pointer"
          >
            <Save className="w-4 h-4" />
            {saving ? 'Saving Changes...' : 'Save Profile Changes'}
          </button>
        </form>

        {/* Enterprise Tools & Supabase Status */}
        <div className="space-y-5">
          <div className="bg-white rounded-3xl border border-slate-200/90 p-6 shadow-sm space-y-3">
            <h3 className="text-sm font-extrabold text-slate-900 flex items-center gap-2">
              <Database className="w-4 h-4 text-emerald-600" />
              Supabase Live Telemetry
            </h3>
            {dbHealth ? (
              <div className="grid grid-cols-2 gap-2.5 text-xs">
                {Object.entries(dbHealth.counts).map(([k, v]) => (
                  <div key={k} className="p-2.5 rounded-xl bg-slate-50 border border-slate-100">
                    <div className="capitalize text-slate-500">{k}</div>
                    <div className="text-base font-extrabold text-slate-900">{v}</div>
                  </div>
                ))}
              </div>
            ) : (
              <p className="text-xs text-slate-500">Connecting to Supabase diagnostics...</p>
            )}
          </div>

          <div className="bg-white rounded-3xl border border-slate-200/90 p-6 shadow-sm space-y-3">
            <h3 className="text-sm font-extrabold text-slate-900">Enterprise Excel Exports</h3>
            <p className="text-xs text-slate-500">
              Download live workbooks generated by ClosedXML on the .NET 10 backend.
            </p>
            <div className="grid grid-cols-2 gap-2">
              {(['customers', 'quotes', 'policies', 'claims'] as const).map((entity) => (
                <a
                  key={entity}
                  href={portalApi.exportExcelUrl(entity)}
                  className="inline-flex items-center justify-center gap-1.5 py-2 px-3 rounded-xl border border-slate-200 hover:bg-slate-50 text-xs font-bold text-slate-700 capitalize"
                >
                  <Download className="w-3.5 h-3.5 text-[#0F4C5C]" />
                  {entity}
                </a>
              ))}
            </div>
          </div>
        </div>
      </div>
    </div>
  );
};
