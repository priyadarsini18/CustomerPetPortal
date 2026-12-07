import React, { useCallback, useEffect, useState } from 'react';
import {
  Calculator,
  ClipboardList,
  LayoutDashboard,
  LogOut,
  PawPrint,
  RefreshCw,
  Shield,
  ShieldCheck,
  UserCheck,
} from 'lucide-react';
import { portalApi } from './api/client';
import { DogLoader } from './components/AnimatedPets';
import { AuthPage } from './components/AuthPage';
import { DashboardView, type PortalTab } from './components/DashboardView';
import { PetsView } from './components/PetsView';
import { QuotesView } from './components/QuotesView';
import { PoliciesView } from './components/PoliciesView';
import { ClaimsView } from './components/ClaimsView';
import { ProfileView } from './components/ProfileView';
import type {
  ClaimDto,
  CustomerDashboardDto,
  CustomerDto,
  LoginResponseDto,
} from './types/portal';

const SESSION_KEY = 'pawshield_embrace_session';

export function App() {
  const [session, setSession] = useState<LoginResponseDto | null>(() => {
    try {
      const raw = localStorage.getItem(SESSION_KEY);
      return raw ? (JSON.parse(raw) as LoginResponseDto) : null;
    } catch {
      return null;
    }
  });

  const [activeTab, setActiveTab] = useState<PortalTab>('dashboard');
  const [dashboard, setDashboard] = useState<CustomerDashboardDto | null>(null);
  const [customer, setCustomer] = useState<CustomerDto | null>(null);
  const [claims, setClaims] = useState<ClaimDto[]>([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [quotePetId, setQuotePetId] = useState<number | null>(null);
  const [claimPolicyNumber, setClaimPolicyNumber] = useState<string | null>(null);

  const loadPortalData = useCallback(async (customerId: number) => {
    setLoading(true);
    setError(null);
    try {
      const [dashData, custData, claimsData] = await Promise.all([
        portalApi.getDashboard(customerId),
        portalApi.getCustomer(customerId),
        portalApi.getCustomerClaims(customerId),
      ]);
      setDashboard(dashData);
      setCustomer(custData);
      setClaims(claimsData);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load portal data.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    if (session?.customerId) {
      void loadPortalData(session.customerId);
    }
  }, [session, loadPortalData]);

  const handleAuthenticated = (nextSession: LoginResponseDto) => {
    localStorage.setItem(SESSION_KEY, JSON.stringify(nextSession));
    setSession(nextSession);
    setActiveTab('dashboard');
  };

  const handleLogout = () => {
    localStorage.removeItem(SESSION_KEY);
    setSession(null);
    setDashboard(null);
    setCustomer(null);
    setClaims([]);
  };

  if (!session || !session.customerId) {
    return <AuthPage onAuthenticated={handleAuthenticated} />;
  }

  const customerId = session.customerId;

  const navItems: { id: PortalTab; label: string; icon: React.FC<{ className?: string }> }[] = [
    { id: 'dashboard', label: 'Dashboard', icon: LayoutDashboard },
    { id: 'pets', label: 'My Pets', icon: PawPrint },
    { id: 'quotes', label: 'Quotes', icon: Calculator },
    { id: 'policies', label: 'Policies', icon: Shield },
    { id: 'claims', label: 'Claims', icon: ClipboardList },
    { id: 'profile', label: 'Profile', icon: UserCheck },
  ];

  return (
    <div className="min-h-screen flex flex-col bg-[#F8FAFB]">
      {/* Top Enterprise Navigation Bar */}
      <header className="sticky top-0 z-40 bg-white/95 backdrop-blur-md border-b border-slate-200/80">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-between gap-4">
          <div className="flex items-center gap-3">
            <div className="w-9 h-9 rounded-xl bg-[#0F4C5C] flex items-center justify-center shadow-sm">
              <ShieldCheck className="w-5 h-5 text-[#FF6B4A]" />
            </div>
            <div>
              <span className="font-extrabold text-slate-900 tracking-tight text-base block leading-none">
                PawShield Embrace
              </span>
              <span className="text-[11px] font-semibold text-slate-500">
                MyEmbrace Customer Portal
              </span>
            </div>
          </div>

          <nav className="hidden md:flex items-center gap-1 bg-slate-100/80 p-1 rounded-2xl">
            {navItems.map((item) => {
              const Icon = item.icon;
              const active = activeTab === item.id;
              return (
                <button
                  key={item.id}
                  onClick={() => setActiveTab(item.id)}
                  className={`inline-flex items-center gap-2 px-3.5 py-2 rounded-xl text-xs font-bold transition cursor-pointer ${
                    active
                      ? 'bg-[#0F4C5C] text-white shadow-sm'
                      : 'text-slate-600 hover:text-slate-900 hover:bg-white/70'
                  }`}
                >
                  <Icon className="w-4 h-4" />
                  {item.label}
                </button>
              );
            })}
          </nav>

          <div className="flex items-center gap-2.5">
            <button
              onClick={() => void loadPortalData(customerId)}
              title="Refresh from Supabase"
              className="p-2 rounded-xl border border-slate-200 hover:bg-slate-50 text-slate-600 cursor-pointer"
            >
              <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
            </button>

            <div className="hidden sm:block text-right">
              <div className="text-xs font-extrabold text-slate-900">
                {customer ? `${customer.firstName} ${customer.lastName}` : session.customerName}
              </div>
              <div className="text-[11px] text-slate-500">{session.email}</div>
            </div>

            <button
              onClick={handleLogout}
              className="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl border border-slate-200 hover:bg-rose-50 hover:border-rose-200 text-xs font-bold text-slate-700 hover:text-rose-700 transition cursor-pointer"
            >
              <LogOut className="w-3.5 h-3.5" />
              <span className="hidden sm:inline">Sign Out</span>
            </button>
          </div>
        </div>

        {/* Mobile Nav */}
        <div className="md:hidden border-t border-slate-100 px-3 py-2 flex gap-1 overflow-x-auto">
          {navItems.map((item) => {
            const Icon = item.icon;
            const active = activeTab === item.id;
            return (
              <button
                key={item.id}
                onClick={() => setActiveTab(item.id)}
                className={`shrink-0 inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-bold cursor-pointer ${
                  active ? 'bg-[#0F4C5C] text-white' : 'text-slate-600 bg-slate-100'
                }`}
              >
                <Icon className="w-3.5 h-3.5" />
                {item.label}
              </button>
            );
          })}
        </div>
      </header>

      {/* Main Content */}
      <main className="flex-1 max-w-7xl w-full mx-auto px-4 sm:px-6 lg:px-8 py-7">
        {error && (
          <div className="mb-6 p-4 rounded-2xl bg-rose-50 border border-rose-200 text-rose-800 text-sm flex items-center justify-between">
            <span>{error}</span>
            <button
              onClick={() => void loadPortalData(customerId)}
              className="px-3 py-1.5 rounded-lg bg-rose-600 text-white text-xs font-bold cursor-pointer"
            >
              Retry
            </button>
          </div>
        )}

        {loading && !dashboard ? (
          <DogLoader label="Fetching your pack, policies, quotes & claims from Supabase..." />
        ) : dashboard && customer ? (
          <>
            {activeTab === 'dashboard' && (
              <DashboardView
                dashboard={dashboard}
                onNavigate={setActiveTab}
                onApproveQuote={async (quoteId) => {
                  await portalApi.approveQuote(quoteId, false);
                  await loadPortalData(customerId);
                }}
              />
            )}

            {activeTab === 'pets' && (
              <PetsView
                customerId={customerId}
                pets={dashboard.pets}
                onRefresh={() => loadPortalData(customerId)}
                onStartQuoteForPet={(petId) => {
                  setQuotePetId(petId);
                  setActiveTab('quotes');
                }}
              />
            )}

            {activeTab === 'quotes' && (
              <QuotesView
                customerId={customerId}
                pets={dashboard.pets}
                quotes={dashboard.quotes}
                initialPetId={quotePetId}
                onRefresh={() => loadPortalData(customerId)}
                onPolicyCreated={() => setActiveTab('policies')}
              />
            )}

            {activeTab === 'policies' && (
              <PoliciesView
                customerId={customerId}
                customerName={dashboard.customerName}
                policies={dashboard.policies}
                onRefresh={() => loadPortalData(customerId)}
                onStartClaimForPolicy={(polNum) => {
                  setClaimPolicyNumber(polNum);
                  setActiveTab('claims');
                }}
              />
            )}

            {activeTab === 'claims' && (
              <ClaimsView
                customerId={customerId}
                policies={dashboard.policies}
                claims={claims}
                initialPolicyNumber={claimPolicyNumber}
                onRefresh={() => loadPortalData(customerId)}
              />
            )}

            {activeTab === 'profile' && (
              <ProfileView
                customer={customer}
                onUpdated={(updated) => {
                  setCustomer(updated);
                  void loadPortalData(customerId);
                }}
              />
            )}
          </>
        ) : null}
      </main>
    </div>
  );
}

export default App;
