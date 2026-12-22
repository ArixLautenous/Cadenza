import React from 'react';
import {
  Disc3,
  Headphones,
  Home,
  Library,
  Plus,
  Search,
  Settings,
  Sliders,
  Sparkles,
  User,
} from 'lucide-react';
import { useApp } from '../context/AppContext';
import { AppPage } from '../types';
import { qualityBadgeText } from '../utils/format';

interface NavItem {
  id: AppPage;
  label: string;
  icon: React.FC<{ className?: string }>;
  artistOnly?: boolean;
}

const NAV_ITEMS: NavItem[] = [
  { id: 'home', label: 'Trang chủ', icon: Home },
  { id: 'search', label: 'Khám phá & Tìm kiếm', icon: Search },
  { id: 'library', label: 'Thư viện', icon: Library },
  { id: 'mashup', label: 'Phòng Mashup AI', icon: Sliders },
  { id: 'artist-studio', label: 'Artist Studio', icon: Sparkles, artistOnly: true },
  { id: 'profile', label: 'Hồ sơ & Gói cước', icon: User },
  { id: 'settings', label: 'Cài đặt & Equalizer', icon: Settings },
];

export const Sidebar: React.FC = () => {
  const { page, setPage, playlists, openPlaylist, selectedPlaylistId, profile } = useApp();
  const badge = qualityBadgeText(profile?.planId ?? 1);

  return (
    <aside className="glass z-10 hidden w-64 shrink-0 flex-col border-r border-white/[0.06] md:flex">
      {/* Brand */}
      <div className="flex items-center gap-3 px-6 py-5">
        <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-amber-500">
          <Headphones className="h-5 w-5 text-zinc-950" strokeWidth={2.5} />
        </div>
        <div>
          <h1 className="font-[var(--font-display)] text-xl font-bold tracking-wide text-white">
            Cadenza
          </h1>
          <p className="text-[10px] font-semibold uppercase tracking-[0.22em] text-amber-400/90">
            Audiophile Studio
          </p>
        </div>
      </div>

      {/* Main Nav */}
      <nav className="flex-1 space-y-1 overflow-y-auto px-3 py-2">
        {NAV_ITEMS.filter((item) => !item.artistOnly || profile?.isArtist).map((item) => {
          const Icon = item.icon;
          const active = page === item.id;
          return (
            <button
              key={item.id}
              onClick={() => setPage(item.id)}
              className={`flex w-full items-center gap-3 rounded-xl px-3.5 py-2.5 text-sm font-medium transition ${
                active
                  ? 'bg-amber-500/15 text-amber-300 ring-1 ring-amber-500/35'
                  : 'text-zinc-400 hover:bg-white/[0.05] hover:text-zinc-100'
              }`}
            >
              <Icon className="h-4.5 w-4.5 shrink-0" />
              <span className="truncate">{item.label}</span>
            </button>
          );
        })}

        {/* Playlists Quick List */}
        <div className="mt-6 border-t border-white/[0.06] pt-4">
          <div className="mb-2 flex items-center justify-between px-3">
            <span className="text-[11px] font-semibold uppercase tracking-wider text-zinc-500">
              Playlist của bạn
            </span>
            <button
              onClick={() => setPage('library')}
              className="rounded-md p-1 text-zinc-400 transition hover:bg-white/10 hover:text-amber-300"
              title="Quản lý playlist"
            >
              <Plus className="h-3.5 w-3.5" />
            </button>
          </div>
          <div className="space-y-0.5">
            {playlists.map((pl) => {
              const active = page === 'playlist' && selectedPlaylistId === pl.id;
              return (
                <button
                  key={pl.id}
                  onClick={() => openPlaylist(pl.id)}
                  className={`flex w-full items-center gap-2.5 rounded-lg px-3 py-2 text-left text-xs transition ${
                    active
                      ? 'bg-white/10 font-medium text-amber-300'
                      : 'text-zinc-400 hover:bg-white/[0.04] hover:text-zinc-100'
                  }`}
                >
                  <Disc3 className="h-3.5 w-3.5 shrink-0 opacity-70" />
                  <span className="truncate">{pl.name}</span>
                </button>
              );
            })}
            {playlists.length === 0 && (
              <p className="px-3 py-2 text-xs text-zinc-600">Chưa có playlist nào</p>
            )}
          </div>
        </div>
      </nav>

      {/* Tier Card */}
      <div className="border-t border-white/[0.06] p-3">
        <button
          onClick={() => setPage('profile')}
          className="flex w-full items-center justify-between rounded-xl border border-white/[0.08] bg-white/[0.03] px-3 py-2.5 text-left transition hover:border-amber-500/35"
        >
          <div>
            <p className="text-[11px] text-zinc-400">Gói hiện tại</p>
            <p className="text-xs font-semibold text-white">{profile?.planName || 'Standard'}</p>
          </div>
          <span className={`rounded-full border px-2 py-0.5 text-[10px] font-bold ${badge.colorClass}`}>
            {badge.sub}
          </span>
        </button>
      </div>
    </aside>
  );
};
