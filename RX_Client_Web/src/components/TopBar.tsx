import React from 'react';
import { BadgeCheck, LogOut, Radio, Search } from 'lucide-react';
import { useApp } from '../context/AppContext';
import { qualityBadgeText } from '../utils/format';

export const TopBar: React.FC = () => {
  const { searchQuery, setSearchQuery, setPage, profile, logout, realtimeStatus, liveListeners } = useApp();
  const badge = qualityBadgeText(profile?.planId ?? 1);

  const handleSearchChange = (value: string) => {
    setSearchQuery(value);
    if (value.trim()) {
      setPage('search');
    }
  };

  return (
    <header className="z-10 flex h-16 shrink-0 items-center justify-between gap-4 border-b border-white/[0.06] bg-black/25 px-6 backdrop-blur-xl">
      {/* Search Bar */}
      <div className="relative w-full max-w-md">
        <Search className="pointer-events-none absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-zinc-400" />
        <input
          type="text"
          value={searchQuery}
          onChange={(e) => handleSearchChange(e.target.value)}
          onFocus={() => setPage('search')}
          placeholder="Tìm bài hát, nghệ sĩ, album, thể loại..."
          className="w-full rounded-full border border-white/[0.09] bg-white/[0.05] py-2 pl-10 pr-4 text-sm text-zinc-100 placeholder-zinc-500 outline-none transition focus:border-amber-500/50 focus:bg-white/[0.08]"
        />
      </div>

      {/* Right User Actions */}
      <div className="flex items-center gap-3">
        {realtimeStatus !== 'disabled' && (
          <button
            type="button"
            onClick={() => setPage('settings')}
            title="Xem trạng thái Supabase Cloud & Realtime"
            className="hidden items-center gap-1.5 rounded-full border border-white/10 bg-white/[0.04] px-2.5 py-1 text-[10px] font-bold tracking-wide text-zinc-200 transition hover:border-amber-500/40 md:inline-flex"
          >
            <Radio
              className={`h-3 w-3 ${
                realtimeStatus === 'connected'
                  ? 'text-emerald-400'
                  : 'text-amber-400'
              }`}
            />
            <span>
              {realtimeStatus === 'connected'
                ? `Live · ${Math.max(1, liveListeners.length)} online`
                : realtimeStatus === 'error'
                ? 'Dự phòng Local'
                : 'Realtime...'}
            </span>
          </button>
        )}

        <span
          className={`hidden items-center gap-1 rounded-full border px-2.5 py-1 text-[10px] font-bold tracking-wide sm:inline-flex ${badge.colorClass}`}
        >
          {badge.label}
        </span>

        <button
          onClick={() => setPage('profile')}
          className="flex items-center gap-2.5 rounded-full border border-white/[0.08] bg-white/[0.04] py-1 pl-1.5 pr-3.5 transition hover:border-amber-500/40"
        >
          {profile?.profileImageUrl ? (
            <img
              src={profile.profileImageUrl}
              alt={profile.username}
              className="h-7 w-7 rounded-full object-cover ring-1 ring-amber-400/40"
            />
          ) : (
            <div className="flex h-7 w-7 items-center justify-center rounded-full bg-amber-500 text-xs font-bold text-zinc-950">
              {(profile?.username || 'C').charAt(0).toUpperCase()}
            </div>
          )}
          <span className="max-w-28 truncate text-xs font-medium text-zinc-100">
            {profile?.username}
          </span>
          {profile?.isVerified && <BadgeCheck className="h-3.5 w-3.5 text-amber-400" />}
        </button>

        <button
          onClick={logout}
          className="rounded-full border border-white/[0.08] p-2 text-zinc-400 transition hover:border-rose-500/40 hover:bg-rose-500/10 hover:text-rose-300"
          title="Đăng xuất"
        >
          <LogOut className="h-4 w-4" />
        </button>
      </div>
    </header>
  );
};
