import React from 'react';

export const HeroDogMascot: React.FC<{ className?: string; mood?: 'happy' | 'excited' }> = ({
  className = 'w-56 h-56',
  mood = 'happy',
}) => (
  <div className={`relative inline-flex items-center justify-center select-none ${className}`}>
    {/* Floating paw prints */}
    <svg
      viewBox="0 0 24 24"
      className="w-6 h-6 text-amber-300/80 absolute -top-1 left-4 animate-float-paw"
      fill="currentColor"
    >
      <circle cx="7" cy="7" r="2.1" />
      <circle cx="12" cy="5.2" r="2.1" />
      <circle cx="17" cy="7" r="2.1" />
      <path d="M12 10.5c-3.2 0-5.5 2.4-5.5 5 0 1.8 1.4 3 3.2 3 .9 0 1.6-.3 2.3-.3s1.4.3 2.3.3c1.8 0 3.2-1.2 3.2-3 0-2.6-2.3-5-5.5-5z" />
    </svg>
    <svg
      viewBox="0 0 24 24"
      className="w-5 h-5 text-rose-300/80 absolute top-8 -right-1 animate-float-paw"
      style={{ animationDelay: '1.2s' }}
      fill="currentColor"
    >
      <path d="M12 21.35l-1.45-1.32C5.4 15.36 2 12.28 2 8.5 2 5.42 4.42 3 7.5 3c1.74 0 3.41.81 4.5 2.09C13.09 3.81 14.76 3 16.5 3 19.58 3 22 5.42 22 8.5c0 3.78-3.4 6.86-8.55 11.54L12 21.35z" />
    </svg>

    <svg viewBox="0 0 220 220" className="w-full h-full drop-shadow-xl" fill="none">
      {/* Ground shadow */}
      <ellipse cx="110" cy="198" rx="68" ry="11" fill="#062832" fillOpacity="0.22" />

      {/* Wagging Tail */}
      <path
        d="M158 156 C188 148, 198 118, 184 104 C176 96, 165 106, 168 118 C170 128, 162 140, 150 144 Z"
        fill="#E09F5A"
        className="animate-tail-wag"
      />

      {/* Body */}
      <g className="animate-dog-breathe">
        <path
          d="M66 130 C62 162, 68 190, 82 194 L138 194 C152 190, 158 162, 154 130 C150 108, 134 100, 110 100 C86 100, 70 108, 66 130 Z"
          fill="#F4B872"
        />
        {/* Chest Patch */}
        <path
          d="M90 116 C86 142, 92 174, 110 178 C128 174, 134 142, 130 116 Z"
          fill="#FFF6E8"
        />
        {/* Teal Embrace Collar */}
        <rect x="78" y="106" width="64" height="13" rx="6.5" fill="#FF6B4A" />
        {/* Collar Tag */}
        <circle cx="110" cy="124" r="8" fill="#FBBF24" stroke="#FFF" strokeWidth="2" />
        <path d="M107 124 L110 127 L114 121" stroke="#0F4C5C" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" />

        {/* Front Paws */}
        <ellipse cx="86" cy="190" rx="13" ry="8" fill="#FCE5C5" />
        <ellipse cx="134" cy="190" rx="13" ry="8" fill="#FCE5C5" />
        <path d="M81 190 v4 M86 190 v5 M91 190 v4" stroke="#D19553" strokeWidth="1.5" strokeLinecap="round" />
        <path d="M129 190 v4 M134 190 v5 M139 190 v4" stroke="#D19553" strokeWidth="1.5" strokeLinecap="round" />
      </g>

      {/* Head */}
      <g>
        {/* Floppy Ears */}
        <path
          d="M66 56 C44 62, 36 96, 48 110 C58 120, 72 104, 72 82 Z"
          fill="#D48842"
          className="animate-ear-perk"
        />
        <path
          d="M154 56 C176 62, 184 96, 172 110 C162 120, 148 104, 148 82 Z"
          fill="#D48842"
          className="animate-ear-perk"
        />

        {/* Face Base */}
        <ellipse cx="110" cy="76" rx="46" ry="42" fill="#F4B872" />
        {/* Forehead highlight */}
        <ellipse cx="110" cy="60" rx="28" ry="18" fill="#F9CA8C" fillOpacity="0.65" />

        {/* Muzzle */}
        <ellipse cx="110" cy="90" rx="24" ry="18" fill="#FFF6E8" />

        {/* Eyes */}
        <g className="animate-blink">
          <circle cx="91" cy="70" r="6" fill="#1E293B" />
          <circle cx="89" cy="68" r="2" fill="#FFFFFF" />
          <circle cx="129" cy="70" r="6" fill="#1E293B" />
          <circle cx="127" cy="68" r="2" fill="#FFFFFF" />
        </g>

        {/* Eyebrows */}
        <path d="M83 59 Q91 55 98 59" stroke="#B46A28" strokeWidth="2.5" strokeLinecap="round" />
        <path d="M122 59 Q129 55 137 59" stroke="#B46A28" strokeWidth="2.5" strokeLinecap="round" />

        {/* Nose */}
        <path
          d="M102 82 C102 77, 118 77, 118 82 C118 87, 113 91, 110 91 C107 91, 102 87, 102 82 Z"
          fill="#1E293B"
        />
        <ellipse cx="107" cy="81" rx="3" ry="1.5" fill="#64748B" />

        {/* Happy Smile + Tongue */}
        <path d="M110 91 L110 95" stroke="#334155" strokeWidth="2.2" strokeLinecap="round" />
        <path d="M98 95 Q104 102 110 95 Q116 102 122 95" stroke="#334155" strokeWidth="2.2" strokeLinecap="round" fill="none" />
        {mood === 'excited' && (
          <path d="M105 97 C105 107, 115 107, 115 97 Z" fill="#FB7185" />
        )}
        {mood === 'happy' && (
          <path d="M106 97 C106 105, 114 105, 114 97 Z" fill="#FB7185" />
        )}

        {/* Rosy Cheeks */}
        <ellipse cx="78" cy="84" rx="6" ry="3.5" fill="#FDA4AF" fillOpacity="0.6" />
        <ellipse cx="142" cy="84" rx="6" ry="3.5" fill="#FDA4AF" fillOpacity="0.6" />
      </g>
    </svg>
  </div>
);

export const AnimatedPetAvatar: React.FC<{ species?: string; size?: 'sm' | 'md' | 'lg' }> = ({
  species = 'Dog',
  size = 'md',
}) => {
  const normalized = species.trim().toLowerCase();
  const dim = size === 'sm' ? 'w-12 h-12' : size === 'lg' ? 'w-24 h-24' : 'w-16 h-16';

  if (normalized === 'cat') {
    return (
      <div className={`${dim} rounded-2xl bg-gradient-to-br from-amber-50 to-orange-100 border border-amber-200/70 flex items-center justify-center shadow-sm`}>
        <svg viewBox="0 0 80 80" className="w-[84%] h-[84%]" fill="none">
          {/* Cat tail */}
          <path
            d="M56 58 C68 56, 70 40, 62 36"
            stroke="#EA580C"
            strokeWidth="5"
            strokeLinecap="round"
            className="animate-cat-tail"
          />
          {/* Ears */}
          <path d="M22 30 L20 12 L34 24 Z" fill="#FB923C" />
          <path d="M58 30 L60 12 L46 24 Z" fill="#FB923C" />
          <path d="M23 27 L22 17 L31 24 Z" fill="#FED7AA" />
          <path d="M57 27 L58 17 L49 24 Z" fill="#FED7AA" />
          {/* Head */}
          <ellipse cx="40" cy="42" rx="20" ry="18" fill="#FDBA74" />
          <ellipse cx="40" cy="48" rx="11" ry="8" fill="#FFF7ED" />
          {/* Eyes */}
          <g className="animate-blink">
            <circle cx="32" cy="39" r="3" fill="#0F172A" />
            <circle cx="48" cy="39" r="3" fill="#0F172A" />
          </g>
          {/* Nose & Whiskers */}
          <path d="M37 45 L43 45 L40 48 Z" fill="#F43F5E" />
          <path d="M20 44 L29 46 M20 49 L29 49 M60 44 L51 46 M60 49 L51 49" stroke="#9A3412" strokeWidth="1.4" strokeLinecap="round" />
          <path d="M35 51 Q40 54 45 51" stroke="#7C2D12" strokeWidth="1.5" strokeLinecap="round" />
        </svg>
      </div>
    );
  }

  return (
    <div className={`${dim} rounded-2xl bg-gradient-to-br from-teal-50 to-emerald-100 border border-teal-200/70 flex items-center justify-center shadow-sm`}>
      <svg viewBox="0 0 80 80" className="w-[84%] h-[84%]" fill="none">
        {/* Tail */}
        <path
          d="M55 56 C67 52, 70 39, 63 35"
          stroke="#D97706"
          strokeWidth="5"
          strokeLinecap="round"
          className="animate-tail-wag"
        />
        {/* Floppy Ears */}
        <ellipse cx="20" cy="38" rx="6" ry="13" fill="#B45309" className="animate-ear-perk" />
        <ellipse cx="60" cy="38" rx="6" ry="13" fill="#B45309" className="animate-ear-perk" />
        {/* Head */}
        <circle cx="40" cy="38" r="19" fill="#F59E0B" />
        <ellipse cx="40" cy="45" rx="11" ry="8" fill="#FEF3C7" />
        {/* Eyes */}
        <g className="animate-blink">
          <circle cx="33" cy="35" r="3" fill="#0F172A" />
          <circle cx="32" cy="34" r="1" fill="#FFF" />
          <circle cx="47" cy="35" r="3" fill="#0F172A" />
          <circle cx="46" cy="34" r="1" fill="#FFF" />
        </g>
        {/* Nose & Smile */}
        <ellipse cx="40" cy="42" rx="4" ry="2.8" fill="#1E293B" />
        <path d="M35 48 Q40 52 45 48" stroke="#1E293B" strokeWidth="1.6" strokeLinecap="round" />
        <path d="M38 49 C38 54, 42 54, 42 49 Z" fill="#FB7185" />
      </svg>
    </div>
  );
};

export const DogLoader: React.FC<{ label?: string }> = ({ label = 'Syncing with Supabase...' }) => (
  <div className="flex flex-col items-center justify-center py-12 gap-3">
    <div className="relative w-20 h-20 flex items-center justify-center">
      <svg viewBox="0 0 90 90" className="w-20 h-20 animate-dog-trot" fill="none">
        <ellipse cx="45" cy="54" rx="22" ry="13" fill="#F59E0B" />
        <path d="M62 48 C72 44, 75 34, 69 30" stroke="#D97706" strokeWidth="4.5" strokeLinecap="round" className="animate-tail-wag" />
        <circle cx="30" cy="36" r="13" fill="#FBBF24" />
        <ellipse cx="22" cy="36" rx="4" ry="9" fill="#B45309" />
        <circle cx="28" cy="34" r="2.2" fill="#0F172A" />
        <ellipse cx="21" cy="39" rx="3" ry="2.2" fill="#1E293B" />
        <rect x="30" y="61" width="5" height="12" rx="2.5" fill="#D97706" />
        <rect x="54" y="61" width="5" height="12" rx="2.5" fill="#D97706" />
      </svg>
    </div>
    <p className="text-sm font-medium text-slate-600">{label}</p>
  </div>
);

export const CoverageRing: React.FC<{
  used: number;
  total: number;
  label?: string;
}> = ({ used, total, label = 'Remaining' }) => {
  const safeTotal = total > 0 ? total : 1;
  const remaining = Math.max(0, total - used);
  const pct = Math.min(100, Math.max(0, (remaining / safeTotal) * 100));
  const radius = 34;
  const circumference = 2 * Math.PI * radius;
  const dashOffset = circumference - (pct / 100) * circumference;

  return (
    <div className="relative inline-flex items-center justify-center w-24 h-24">
      <svg className="w-24 h-24 -rotate-90" viewBox="0 0 84 84">
        <circle cx="42" cy="42" r={radius} stroke="#E2E8F0" strokeWidth="7" fill="none" />
        <circle
          cx="42"
          cy="42"
          r={radius}
          stroke="#0F4C5C"
          strokeWidth="7"
          strokeLinecap="round"
          fill="none"
          strokeDasharray={circumference}
          strokeDashoffset={dashOffset}
          className="transition-all duration-700 ease-out"
        />
      </svg>
      <div className="absolute inset-0 flex flex-col items-center justify-center text-center">
        <span className="text-xs font-bold text-[#0F4C5C]">{Math.round(pct)}%</span>
        <span className="text-[10px] text-slate-500 leading-tight">{label}</span>
      </div>
    </div>
  );
};
