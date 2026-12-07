import React, { useEffect, useState } from 'react';
import {
  AlertCircle,
  ArrowRight,
  CheckCircle2,
  Database,
  Eye,
  EyeOff,
  HeartHandshake,
  Lock,
  Mail,
  MapPin,
  Phone,
  ShieldCheck,
  Sparkles,
  User,
} from 'lucide-react';
import { portalApi } from '../api/client';
import type { DbHealthDto, LoginResponseDto } from '../types/portal';
import { HeroDogMascot } from './AnimatedPets';

interface AuthPageProps {
  onAuthenticated: (session: LoginResponseDto) => void;
}

export const AuthPage: React.FC<AuthPageProps> = ({ onAuthenticated }) => {
  const [mode, setMode] = useState<'login' | 'register'>('login');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [showPassword, setShowPassword] = useState(false);
  const [dbHealth, setDbHealth] = useState<DbHealthDto | null>(null);
  const [dbError, setDbError] = useState<string | null>(null);

  // Login state
  const [loginEmail, setLoginEmail] = useState('');
  const [loginPassword, setLoginPassword] = useState('');

  // Register state
  const [regForm, setRegForm] = useState({
    firstName: '',
    lastName: '',
    email: '',
    phone: '',
    communicationPreference: 'Email',
    addressLine1: '',
    city: '',
    state: '',
    zipCode: '',
    password: '',
    confirmPassword: '',
  });

  useEffect(() => {
    portalApi
      .checkDb()
      .then((res) => {
        setDbHealth(res);
        setDbError(null);
      })
      .catch((err) => {
        setDbError(err instanceof Error ? err.message : 'DB Offline');
      });
  }, []);

  const handleLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSuccess(null);
    setLoading(true);
    try {
      const res = await portalApi.login({
        userName: loginEmail.trim(),
        password: loginPassword,
      });
      if (!res.customerId) {
        throw new Error('This login account is not linked to a customer profile.');
      }
      onAuthenticated(res);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Unable to sign in.');
    } finally {
      setLoading(false);
    }
  };

  const handleRegister = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSuccess(null);

    if (regForm.password.length < 6) {
      setError('Password must be at least 6 characters long.');
      return;
    }
    if (regForm.password !== regForm.confirmPassword) {
      setError('Password and Confirm Password do not match.');
      return;
    }

    setLoading(true);
    try {
      await portalApi.registerCustomer(regForm);
      setSuccess('Account created! Signing you into your portal...');
      const session = await portalApi.login({
        userName: regForm.email.trim(),
        password: regForm.password,
      });
      onAuthenticated(session);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Registration failed.');
    } finally {
      setLoading(false);
    }
  };

  const passwordStrength = (() => {
    const p = regForm.password;
    if (!p) return 0;
    let score = 0;
    if (p.length >= 6) score += 1;
    if (/[A-Z]/.test(p) && /[a-z]/.test(p)) score += 1;
    if (/\d/.test(p)) score += 1;
    if (/[^A-Za-z0-9]/.test(p)) score += 1;
    return score;
  })();

  return (
    <div className="min-h-screen flex flex-col lg:flex-row bg-[#F8FAFB]">
      {/* Left Brand Showcase (Embrace-inspired) */}
      <div className="lg:w-[46%] bg-gradient-to-br from-[#09323D] via-[#0F4C5C] to-[#166678] text-white p-8 lg:p-12 flex flex-col justify-between relative overflow-hidden">
        <div className="absolute -top-24 -right-24 w-72 h-72 rounded-full bg-teal-400/10 blur-2xl pointer-events-none" />
        <div className="absolute -bottom-24 -left-24 w-80 h-80 rounded-full bg-[#FF6B4A]/15 blur-2xl pointer-events-none" />

        <div className="relative z-10 flex items-center justify-between">
          <div className="flex items-center gap-3">
            <div className="w-11 h-11 rounded-2xl bg-[#FF6B4A] flex items-center justify-center shadow-lg shadow-[#FF6B4A]/30">
              <ShieldCheck className="w-6 h-6 text-white" />
            </div>
            <div>
              <span className="text-xl font-extrabold tracking-tight block">PawShield Embrace</span>
              <span className="text-xs text-teal-200 font-medium tracking-wide uppercase">
                Enterprise Pet Insurance Portal
              </span>
            </div>
          </div>

          <div
            className={`inline-flex items-center gap-1.5 px-3 py-1 rounded-full text-xs font-semibold backdrop-blur-sm border ${
              dbHealth?.connected
                ? 'bg-emerald-500/20 border-emerald-300/30 text-emerald-100'
                : 'bg-amber-500/20 border-amber-300/30 text-amber-100'
            }`}
          >
            <Database className="w-3.5 h-3.5" />
            {dbHealth?.connected
              ? `Supabase Live (${dbHealth.counts.customers} customers)`
              : dbError
              ? 'API Connecting...'
              : 'Checking Supabase...'}
          </div>
        </div>

        <div className="relative z-10 my-8 flex flex-col items-center text-center">
          <HeroDogMascot className="w-52 h-52 mb-4" mood={mode === 'register' ? 'excited' : 'happy'} />
          <div className="inline-flex items-center gap-1.5 px-3 py-1 rounded-full bg-white/10 border border-white/15 text-xs font-semibold text-amber-200 mb-4">
            <Sparkles className="w-3.5 h-3.5" />
            Inspired by MyEmbrace Care Experience
          </div>
          <h1 className="text-3xl lg:text-4xl font-extrabold leading-tight tracking-tight mb-3">
            Complete protection for every wag &amp; purr.
          </h1>
          <p className="text-teal-100/90 text-sm lg:text-base max-w-md leading-relaxed">
            Manage your pet profiles, customize &amp; approve instant quotes, view active policies in real time, and
            submit itemized vet claims in under 2 minutes.
          </p>
        </div>

        <div className="relative z-10 grid grid-cols-1 sm:grid-cols-3 gap-3">
          {[
            { icon: ShieldCheck, title: 'Up to 90%', desc: 'Vet bill reimbursement' },
            { icon: HeartHandshake, title: 'Wellness+', desc: 'Routine care rewards' },
            { icon: CheckCircle2, title: 'Fast Claims', desc: 'Itemized EOB tracking' },
          ].map((item) => (
            <div
              key={item.title}
              className="rounded-2xl bg-white/10 border border-white/15 p-3.5 backdrop-blur-sm"
            >
              <item.icon className="w-5 h-5 text-[#FF6B4A] mb-1.5" />
              <div className="text-sm font-bold">{item.title}</div>
              <div className="text-xs text-teal-100/80">{item.desc}</div>
            </div>
          ))}
        </div>
      </div>

      {/* Right Auth Form Panel */}
      <div className="flex-1 flex items-center justify-center p-6 sm:p-10 lg:p-14 overflow-y-auto">
        <div className="w-full max-w-xl animate-slide-up">
          {/* Tabs */}
          <div className="bg-slate-200/70 p-1.5 rounded-2xl inline-flex w-full mb-7">
            <button
              type="button"
              onClick={() => {
                setMode('login');
                setError(null);
              }}
              className={`flex-1 py-2.5 px-4 rounded-xl text-sm font-bold transition-all cursor-pointer ${
                mode === 'login'
                  ? 'bg-white text-[#0F4C5C] shadow-sm'
                  : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              Sign In to Portal
            </button>
            <button
              type="button"
              onClick={() => {
                setMode('register');
                setError(null);
              }}
              className={`flex-1 py-2.5 px-4 rounded-xl text-sm font-bold transition-all cursor-pointer ${
                mode === 'register'
                  ? 'bg-white text-[#0F4C5C] shadow-sm'
                  : 'text-slate-600 hover:text-slate-900'
              }`}
            >
              Register New Customer
            </button>
          </div>

          {error && (
            <div className="mb-5 p-4 rounded-2xl bg-rose-50 border border-rose-200 flex items-start gap-3 text-rose-800 text-sm">
              <AlertCircle className="w-5 h-5 shrink-0 text-rose-500 mt-0.5" />
              <span>{error}</span>
            </div>
          )}

          {success && (
            <div className="mb-5 p-4 rounded-2xl bg-emerald-50 border border-emerald-200 flex items-start gap-3 text-emerald-800 text-sm">
              <CheckCircle2 className="w-5 h-5 shrink-0 text-emerald-600 mt-0.5" />
              <span>{success}</span>
            </div>
          )}

          {mode === 'login' ? (
            <div className="bg-white rounded-3xl border border-slate-200/90 shadow-xl shadow-slate-200/40 p-7 sm:p-9">
              <h2 className="text-2xl font-extrabold text-slate-900">Welcome back</h2>
              <p className="text-sm text-slate-500 mt-1 mb-6">
                Sign in with your registered email address and password to access your pets, quotes, policies, and claims.
              </p>

              <form onSubmit={handleLogin} className="space-y-4">
                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1.5">
                    Email / Username
                  </label>
                  <div className="relative">
                    <Mail className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
                    <input
                      type="text"
                      required
                      value={loginEmail}
                      onChange={(e) => setLoginEmail(e.target.value)}
                      placeholder="you@example.com"
                      className="w-full pl-10 pr-4 py-3 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] focus:ring-2 focus:ring-[#0F4C5C]/15 outline-none text-sm transition"
                    />
                  </div>
                </div>

                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1.5">
                    Password
                  </label>
                  <div className="relative">
                    <Lock className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
                    <input
                      type={showPassword ? 'text' : 'password'}
                      required
                      value={loginPassword}
                      onChange={(e) => setLoginPassword(e.target.value)}
                      placeholder="Enter your password"
                      className="w-full pl-10 pr-11 py-3 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] focus:ring-2 focus:ring-[#0F4C5C]/15 outline-none text-sm transition"
                    />
                    <button
                      type="button"
                      onClick={() => setShowPassword((v) => !v)}
                      className="absolute right-3.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-700 cursor-pointer"
                    >
                      {showPassword ? <EyeOff className="w-4 h-4" /> : <Eye className="w-4 h-4" />}
                    </button>
                  </div>
                </div>

                <button
                  type="submit"
                  disabled={loading}
                  className="w-full mt-2 py-3.5 px-5 rounded-xl bg-[#0F4C5C] hover:bg-[#09323D] disabled:opacity-60 text-white font-bold text-sm flex items-center justify-center gap-2 shadow-lg shadow-[#0F4C5C]/25 transition cursor-pointer"
                >
                  {loading ? 'Signing in...' : 'Sign In to MyEmbrace Portal'}
                  <ArrowRight className="w-4 h-4" />
                </button>
              </form>

              <div className="mt-6 pt-5 border-t border-slate-100 flex items-center justify-between text-xs text-slate-500">
                <span>New to PawShield Embrace?</span>
                <button
                  type="button"
                  onClick={() => setMode('register')}
                  className="font-bold text-[#FF6B4A] hover:underline cursor-pointer"
                >
                  Create a customer account →
                </button>
              </div>
            </div>
          ) : (
            <div className="bg-white rounded-3xl border border-slate-200/90 shadow-xl shadow-slate-200/40 p-7 sm:p-9">
              <h2 className="text-2xl font-extrabold text-slate-900">Create your pet parent account</h2>
              <p className="text-sm text-slate-500 mt-1 mb-6">
                Register once to enroll your pets, approve tailored quotes, and manage claims with Supabase sync.
              </p>

              <form onSubmit={handleRegister} className="space-y-4">
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                  <div>
                    <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                      First Name *
                    </label>
                    <div className="relative">
                      <User className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
                      <input
                        type="text"
                        required
                        value={regForm.firstName}
                        onChange={(e) => setRegForm({ ...regForm, firstName: e.target.value })}
                        placeholder="Ani"
                        className="w-full pl-10 pr-3 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                      />
                    </div>
                  </div>
                  <div>
                    <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                      Last Name *
                    </label>
                    <input
                      type="text"
                      required
                      value={regForm.lastName}
                      onChange={(e) => setRegForm({ ...regForm, lastName: e.target.value })}
                      placeholder="R"
                      className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                    />
                  </div>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                  <div>
                    <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                      Email Address *
                    </label>
                    <div className="relative">
                      <Mail className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
                      <input
                        type="email"
                        required
                        value={regForm.email}
                        onChange={(e) => setRegForm({ ...regForm, email: e.target.value })}
                        placeholder="you@gmail.com"
                        className="w-full pl-10 pr-3 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                      />
                    </div>
                  </div>
                  <div>
                    <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                      Phone Number *
                    </label>
                    <div className="relative">
                      <Phone className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
                      <input
                        type="tel"
                        required
                        value={regForm.phone}
                        onChange={(e) => setRegForm({ ...regForm, phone: e.target.value })}
                        placeholder="9876547890"
                        className="w-full pl-10 pr-3 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                      />
                    </div>
                  </div>
                </div>

                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Street Address *
                  </label>
                  <div className="relative">
                    <MapPin className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
                    <input
                      type="text"
                      required
                      value={regForm.addressLine1}
                      onChange={(e) => setRegForm({ ...regForm, addressLine1: e.target.value })}
                      placeholder="12 Velachery Main Road"
                      className="w-full pl-10 pr-3 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                    />
                  </div>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
                  <div>
                    <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                      City *
                    </label>
                    <input
                      type="text"
                      required
                      value={regForm.city}
                      onChange={(e) => setRegForm({ ...regForm, city: e.target.value })}
                      placeholder="Chennai"
                      className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                    />
                  </div>
                  <div>
                    <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                      State *
                    </label>
                    <input
                      type="text"
                      required
                      value={regForm.state}
                      onChange={(e) => setRegForm({ ...regForm, state: e.target.value })}
                      placeholder="Tamil Nadu"
                      className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                    />
                  </div>
                  <div>
                    <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                      Zip Code *
                    </label>
                    <input
                      type="text"
                      required
                      value={regForm.zipCode}
                      onChange={(e) => setRegForm({ ...regForm, zipCode: e.target.value })}
                      placeholder="600042"
                      className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                    />
                  </div>
                </div>

                <div>
                  <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                    Communication Preference
                  </label>
                  <div className="grid grid-cols-3 gap-2">
                    {['Email', 'SMS', 'Phone'].map((pref) => (
                      <button
                        key={pref}
                        type="button"
                        onClick={() => setRegForm({ ...regForm, communicationPreference: pref })}
                        className={`py-2 rounded-xl text-xs font-bold border transition cursor-pointer ${
                          regForm.communicationPreference === pref
                            ? 'bg-[#0F4C5C]/10 border-[#0F4C5C] text-[#0F4C5C]'
                            : 'border-slate-200 text-slate-600 hover:bg-slate-50'
                        }`}
                      >
                        {pref}
                      </button>
                    ))}
                  </div>
                </div>

                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                  <div>
                    <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                      Password *
                    </label>
                    <input
                      type={showPassword ? 'text' : 'password'}
                      required
                      minLength={6}
                      value={regForm.password}
                      onChange={(e) => setRegForm({ ...regForm, password: e.target.value })}
                      placeholder="Min 6 characters"
                      className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                    />
                    <div className="flex gap-1 mt-1.5">
                      {[1, 2, 3, 4].map((lvl) => (
                        <div
                          key={lvl}
                          className={`h-1 flex-1 rounded-full transition-colors ${
                            passwordStrength >= lvl
                              ? passwordStrength >= 3
                                ? 'bg-emerald-500'
                                : 'bg-amber-400'
                              : 'bg-slate-200'
                          }`}
                        />
                      ))}
                    </div>
                  </div>
                  <div>
                    <label className="block text-xs font-bold uppercase tracking-wider text-slate-600 mb-1">
                      Confirm Password *
                    </label>
                    <input
                      type={showPassword ? 'text' : 'password'}
                      required
                      value={regForm.confirmPassword}
                      onChange={(e) => setRegForm({ ...regForm, confirmPassword: e.target.value })}
                      placeholder="Re-enter password"
                      className="w-full px-3.5 py-2.5 rounded-xl border border-slate-200 bg-slate-50/70 focus:bg-white focus:border-[#0F4C5C] outline-none text-sm"
                    />
                  </div>
                </div>

                <button
                  type="submit"
                  disabled={loading}
                  className="w-full py-3.5 px-5 rounded-xl bg-[#FF6B4A] hover:bg-[#ea5838] disabled:opacity-60 text-white font-bold text-sm flex items-center justify-center gap-2 shadow-lg shadow-[#FF6B4A]/25 transition cursor-pointer"
                >
                  {loading ? 'Creating account...' : 'Complete Registration & Sign In'}
                  <ArrowRight className="w-4 h-4" />
                </button>
              </form>
            </div>
          )}
        </div>
      </div>
    </div>
  );
};
