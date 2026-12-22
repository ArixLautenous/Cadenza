import React from 'react';
import {
  Mic2,
  Pause,
  Play,
  Repeat,
  Repeat1,
  Shuffle,
  SkipBack,
  SkipForward,
  Sliders,
  Sparkles,
  Volume2,
  VolumeX,
} from 'lucide-react';
import { useApp } from '../context/AppContext';
import { formatDuration, qualityBadgeText } from '../utils/format';

export const PlayerBar: React.FC = () => {
  const {
    currentSong,
    isPlaying,
    currentTime,
    duration,
    volume,
    shuffle,
    repeatMode,
    stemMode,
    profile,
    togglePlay,
    nextTrack,
    prevTrack,
    seek,
    setVolume,
    toggleShuffle,
    cycleRepeat,
    page,
    setPage,
    toggleNowPlaying,
    ambientGlowEnabled,
    toggleAmbientGlow,
    eqGains,
  } = useApp();

  const eqActive = eqGains.some((g) => Math.abs(g) > 0.1);
  const badge = qualityBadgeText(profile?.planId ?? 1);

  return (
    <footer className="glass z-20 flex h-24 shrink-0 items-center justify-between gap-4 border-t border-white/[0.08] px-4 sm:px-6">
      {/* Left: Track Info (Toggle Now Playing <-> previous page) */}
      <div
        onClick={toggleNowPlaying}
        title={page === 'now-playing' ? 'Quay lại trang trước' : 'Mở Now Playing & Karaoke'}
        className={`flex w-64 min-w-0 cursor-pointer items-center gap-3.5 rounded-xl p-1.5 transition ${
          page === 'now-playing'
            ? 'bg-amber-500/12 ring-1 ring-amber-500/35'
            : 'hover:bg-white/[0.04]'
        }`}
      >
        <div className="relative h-14 w-14 shrink-0 overflow-hidden rounded-xl bg-zinc-800 ring-1 ring-white/10">
          {currentSong ? (
            <img src={currentSong.thumbnailUrl} alt={currentSong.title} className="h-full w-full object-cover" />
          ) : (
            <div className="flex h-full w-full items-center justify-center text-zinc-600">
              <Mic2 className="h-5 w-5" />
            </div>
          )}
        </div>
        <div className="min-w-0 flex-1">
          <p className="truncate text-sm font-semibold text-white">
            {currentSong ? currentSong.title : 'Chưa chọn bài hát'}
          </p>
          <p className="truncate text-xs text-zinc-400">
            {currentSong ? currentSong.artistName : 'Khám phá kho nhạc Cadenza'}
          </p>
          <div className="mt-1 flex items-center gap-1.5">
            <span className={`rounded border px-1.5 py-px text-[9px] font-bold ${badge.colorClass}`}>
              {badge.sub}
            </span>
            {stemMode && (
              <span className="rounded border border-sky-400/40 bg-sky-500/20 px-1.5 py-px text-[9px] font-bold text-sky-300">
                STEM LIVE
              </span>
            )}
          </div>
        </div>
      </div>

      {/* Center: Transport & Seek */}
      <div className="flex max-w-xl flex-1 flex-col items-center gap-2">
        <div className="flex items-center gap-4">
          <button
            onClick={toggleShuffle}
            className={`transition ${shuffle ? 'text-amber-400' : 'text-zinc-400 hover:text-white'}`}
            title="Phát ngẫu nhiên"
          >
            <Shuffle className="h-4 w-4" />
          </button>

          <button
            onClick={prevTrack}
            className="text-zinc-300 transition hover:text-white"
            title="Bài trước"
          >
            <SkipBack className="h-5 w-5 fill-current" />
          </button>

          <button
            onClick={togglePlay}
            className="flex h-10 w-10 items-center justify-center rounded-full bg-amber-500 text-zinc-950 transition hover:scale-105 hover:bg-amber-400"
            title={isPlaying ? 'Tạm dừng' : 'Phát nhạc'}
          >
            {isPlaying ? <Pause className="h-5 w-5 fill-current" /> : <Play className="ml-0.5 h-5 w-5 fill-current" />}
          </button>

          <button
            onClick={nextTrack}
            className="text-zinc-300 transition hover:text-white"
            title="Bài tiếp theo"
          >
            <SkipForward className="h-5 w-5 fill-current" />
          </button>

          <button
            onClick={cycleRepeat}
            className={`transition ${repeatMode !== 'off' ? 'text-amber-400' : 'text-zinc-400 hover:text-white'}`}
            title="Chế độ lặp"
          >
            {repeatMode === 'one' ? <Repeat1 className="h-4 w-4" /> : <Repeat className="h-4 w-4" />}
          </button>
        </div>

        <div className="flex w-full items-center gap-3">
          <span className="w-10 text-right text-[11px] tabular-nums text-zinc-400">
            {formatDuration(currentTime)}
          </span>
          <input
            type="range"
            min={0}
            max={Math.max(duration, 1)}
            step={0.1}
            value={Math.min(currentTime, Math.max(duration, 1))}
            onChange={(e) => seek(Number(e.target.value))}
            className="cadenza-slider flex-1"
          />
          <span className="w-10 text-[11px] tabular-nums text-zinc-400">
            {formatDuration(duration)}
          </span>
        </div>
      </div>

      {/* Right: Ambient Glow / Karaoke / EQ / Volume */}
      <div className="hidden w-72 items-center justify-end gap-2 lg:flex">
        <button
          onClick={toggleAmbientGlow}
          className={`rounded-lg p-2 transition ${
            ambientGlowEnabled
              ? 'bg-amber-500/15 text-amber-400 hover:bg-amber-500/25'
              : 'text-zinc-500 hover:bg-white/10 hover:text-zinc-200'
          }`}
          title={ambientGlowEnabled ? 'Tắt quầng sáng theo ảnh bìa' : 'Bật quầng sáng theo ảnh bìa'}
        >
          <Sparkles className="h-4 w-4" />
        </button>

        <button
          onClick={toggleNowPlaying}
          className={`rounded-lg p-2 transition ${
            page === 'now-playing'
              ? 'bg-sky-500/20 text-sky-300'
              : currentSong?.hasStems
              ? 'text-sky-400 hover:bg-sky-500/15'
              : 'text-zinc-400 hover:bg-white/10 hover:text-white'
          }`}
          title={page === 'now-playing' ? 'Quay lại trang trước' : 'Mở Now Playing & Karaoke'}
        >
          <Mic2 className="h-4 w-4" />
        </button>

        <button
          onClick={() => setPage('settings')}
          className={`rounded-lg p-2 transition ${
            eqActive ? 'text-amber-400 hover:bg-amber-500/15' : 'text-zinc-400 hover:bg-white/10 hover:text-white'
          }`}
          title="Mở Bộ chỉnh âm 10 băng tần"
        >
          <Sliders className="h-4 w-4" />
        </button>

        <button
          onClick={() => setVolume(volume > 0 ? 0 : 0.85)}
          className="text-zinc-400 transition hover:text-white"
          title="Tắt / Bật tiếng"
        >
          {volume === 0 ? <VolumeX className="h-4 w-4" /> : <Volume2 className="h-4 w-4" />}
        </button>

        <input
          type="range"
          min={0}
          max={1}
          step={0.01}
          value={volume}
          onChange={(e) => setVolume(Number(e.target.value))}
          className="cadenza-slider w-24"
        />
      </div>
    </footer>
  );
};
