import React, { useEffect, useMemo, useRef, useState } from 'react';
import { ChevronDown, Crown, Info, ListMusic, Mic2, Play, Trash2, Volume2, VolumeX } from 'lucide-react';
import { useApp } from '../context/AppContext';
import { formatDuration, formatNumber, qualityBadgeText } from '../utils/format';
import { findActiveLyricIndex, parseLyrics } from '../utils/lrc';

type Tab = 'queue' | 'lyrics' | 'info';

export const NowPlayingPage: React.FC = () => {
  const {
    currentSong,
    queue,
    currentIndex,
    currentTime,
    vocalMix,
    stemMode,
    profile,
    playSong,
    removeFromQueue,
    setVocalMix,
    seek,
    toggleNowPlaying,
    ambientGlowEnabled,
  } = useApp();

  const [tab, setTab] = useState<Tab>('lyrics');
  const activeLineRef = useRef<HTMLParagraphElement | null>(null);

  const parsedLyrics = useMemo(() => parseLyrics(currentSong?.lyrics), [currentSong?.lyrics]);
  const activeLyricIdx = useMemo(
    () => (parsedLyrics.synced ? findActiveLyricIndex(parsedLyrics.lines, currentTime) : -1),
    [parsedLyrics, currentTime]
  );

  useEffect(() => {
    if (tab === 'lyrics' && activeLineRef.current) {
      activeLineRef.current.scrollIntoView({ behavior: 'smooth', block: 'center' });
    }
  }, [activeLyricIdx, tab]);

  if (!currentSong) {
    return (
      <div className="glass flex h-[70vh] flex-col items-center justify-center rounded-3xl text-zinc-400">
        <Mic2 className="mb-4 h-14 w-14 text-amber-400/50" />
        <p className="text-lg font-semibold text-white">Chưa có bài hát nào đang phát</p>
        <p className="mt-1 text-sm text-zinc-500">Chọn một bản nhạc từ Trang chủ hoặc Thư viện để thưởng thức.</p>
      </div>
    );
  }

  const badge = qualityBadgeText(profile?.planId ?? 1);

  return (
    <div className="space-y-4 pb-12">
      <div className="flex items-center justify-between">
        <button
          onClick={toggleNowPlaying}
          className="inline-flex items-center gap-1.5 rounded-full border border-white/10 bg-white/[0.04] px-3.5 py-1.5 text-xs font-medium text-zinc-300 transition hover:border-amber-400/40 hover:text-amber-300"
        >
          <ChevronDown className="h-4 w-4" />
          Thu gọn
        </button>
      </div>

      <div className="grid grid-cols-1 gap-8 lg:grid-cols-12">
      {/* Left: Cover Art + Live Karaoke Stem Mixer */}
      <div className="flex flex-col items-center lg:col-span-5">
        <div className="relative w-full max-w-md">
          {ambientGlowEnabled && (
            <div className="pointer-events-none absolute -inset-4 rounded-[2.5rem] bg-amber-500/15 blur-2xl" />
          )}
          <div className="relative aspect-square overflow-hidden rounded-3xl shadow-2xl ring-1 ring-white/15">
            <img
              src={currentSong.thumbnailUrl}
              alt={currentSong.title}
              className="h-full w-full object-cover"
            />
          </div>
        </div>

        <div className="mt-6 w-full max-w-md text-center">
          <h2 className="font-[var(--font-display)] text-2xl font-bold text-white sm:text-3xl">
            {currentSong.title}
          </h2>
          <p className="mt-1.5 text-sm text-zinc-400">
            {currentSong.artistName} • {currentSong.albumName}
          </p>
          <div className="mt-3 flex items-center justify-center gap-2">
            <span className={`rounded-full border px-2.5 py-0.5 text-[10px] font-bold ${badge.colorClass}`}>
              {badge.label} • {badge.sub}
            </span>
            {currentSong.isExclusive && (
              <span className="inline-flex items-center gap-1 rounded-full border border-amber-400/40 bg-amber-500/15 px-2.5 py-0.5 text-[10px] font-bold text-amber-300">
                <Crown className="h-3 w-3" />
                Độc quyền
              </span>
            )}
          </div>
        </div>

        {/* Live Karaoke Stem Mixer Card */}
        <div className="glass mt-6 w-full max-w-md rounded-2xl p-4">
          <div className="mb-2 flex items-center justify-between">
            <div className="flex items-center gap-2 text-xs font-semibold text-white">
              <Mic2 className={`h-4 w-4 ${stemMode ? 'text-sky-400' : 'text-zinc-400'}`} />
              Live Karaoke Stem Mixer
            </div>
            {currentSong.hasStems ? (
              <span
                className={`rounded-full px-2 py-0.5 text-[10px] font-bold ${
                  stemMode
                    ? 'bg-sky-500/20 text-sky-300 ring-1 ring-sky-400/40'
                    : 'bg-white/10 text-zinc-300'
                }`}
              >
                {Math.round(vocalMix * 100)}% Vocal
              </span>
            ) : (
              <span className="text-[10px] text-zinc-500">Chưa tách stem</span>
            )}
          </div>

          {currentSong.hasStems ? (
            <>
              <p className="mb-3 text-[11px] text-zinc-400">
                Kéo thanh trượt để hạ giọng ca sĩ xuống thành Beat Karaoke mà không ngắt nhạc.
              </p>
              <div className="flex items-center gap-3">
                <button
                  onClick={() => void setVocalMix(0)}
                  className="rounded-lg bg-sky-500/15 px-2.5 py-1.5 text-[11px] font-semibold text-sky-300 transition hover:bg-sky-500/30"
                  title="Tắt giọng hát (Karaoke)"
                >
                  <VolumeX className="inline h-3.5 w-3.5 mr-1" />
                  Beat
                </button>
                <input
                  type="range"
                  min={0}
                  max={1}
                  step={0.01}
                  value={vocalMix}
                  onChange={(e) => void setVocalMix(Number(e.target.value))}
                  className="cadenza-slider cyan flex-1"
                />
                <button
                  onClick={() => void setVocalMix(1)}
                  className="rounded-lg bg-white/10 px-2.5 py-1.5 text-[11px] font-semibold text-zinc-200 transition hover:bg-white/20"
                  title="Bản gốc đầy đủ Vocal"
                >
                  <Volume2 className="inline h-3.5 w-3.5 mr-1" />
                  Gốc
                </button>
              </div>
            </>
          ) : (
            <p className="text-xs text-zinc-500">
              Bài hát này chưa có file tách Beat / Vocal WAV. Hãy thử các bài có nhãn <span className="text-sky-300 font-semibold">Karaoke AI</span>.
            </p>
          )}
        </div>
      </div>

      {/* Right: 3 Tabs (Tiếp theo / Lời nhạc / Thông tin bài nhạc) */}
      <div className="glass flex min-h-[540px] flex-col rounded-3xl p-5 lg:col-span-7">
        <div className="mb-4 flex gap-2 border-b border-white/[0.08] pb-3">
          <button
            onClick={() => setTab('queue')}
            className={`inline-flex items-center gap-2 rounded-xl px-4 py-2 text-xs font-semibold transition ${
              tab === 'queue' ? 'bg-amber-500 text-zinc-950' : 'text-zinc-400 hover:bg-white/5 hover:text-white'
            }`}
          >
            <ListMusic className="h-4 w-4" />
            Tiếp theo ({queue.length})
          </button>
          <button
            onClick={() => setTab('lyrics')}
            className={`inline-flex items-center gap-2 rounded-xl px-4 py-2 text-xs font-semibold transition ${
              tab === 'lyrics' ? 'bg-amber-500 text-zinc-950' : 'text-zinc-400 hover:bg-white/5 hover:text-white'
            }`}
          >
            <Mic2 className="h-4 w-4" />
            Lời nhạc {parsedLyrics.synced && '• LRC'}
          </button>
          <button
            onClick={() => setTab('info')}
            className={`inline-flex items-center gap-2 rounded-xl px-4 py-2 text-xs font-semibold transition ${
              tab === 'info' ? 'bg-amber-500 text-zinc-950' : 'text-zinc-400 hover:bg-white/5 hover:text-white'
            }`}
          >
            <Info className="h-4 w-4" />
            Thông tin bài nhạc
          </button>
        </div>

        {/* Tab 1: Queue */}
        {tab === 'queue' && (
          <div className="flex-1 space-y-1.5 overflow-y-auto pr-1">
            {queue.map((song, idx) => {
              const active = idx === currentIndex;
              return (
                <div
                  key={`${song.id}-${idx}`}
                  className={`flex items-center gap-3 rounded-xl px-3 py-2 transition ${
                    active ? 'bg-amber-500/15 ring-1 ring-amber-500/35' : 'hover:bg-white/[0.05]'
                  }`}
                >
                  <button
                    onClick={() => void playSong(song, queue)}
                    className="relative h-10 w-10 shrink-0 overflow-hidden rounded-lg"
                  >
                    <img src={song.thumbnailUrl} alt={song.title} className="h-full w-full object-cover" />
                    <div className="absolute inset-0 flex items-center justify-center bg-black/40 opacity-0 transition hover:opacity-100">
                      <Play className="h-4 w-4 fill-white text-white" />
                    </div>
                  </button>
                  <div onClick={() => void playSong(song, queue)} className="min-w-0 flex-1 cursor-pointer">
                    <p className={`truncate text-sm font-medium ${active ? 'text-amber-300' : 'text-white'}`}>
                      {song.title}
                    </p>
                    <p className="truncate text-xs text-zinc-400">{song.artistName}</p>
                  </div>
                  <span className="text-xs tabular-nums text-zinc-500">{formatDuration(song.duration)}</span>
                  <button
                    onClick={() => removeFromQueue(idx)}
                    className="rounded-lg p-1.5 text-zinc-500 hover:bg-rose-500/15 hover:text-rose-400"
                    title="Xóa khỏi hàng đợi"
                  >
                    <Trash2 className="h-3.5 w-3.5" />
                  </button>
                </div>
              );
            })}
          </div>
        )}

        {/* Tab 2: Lyrics (.lrc synced or plain) */}
        {tab === 'lyrics' && (
          <div className="flex-1 overflow-y-auto px-2 py-4">
            {parsedLyrics.lines.length > 0 ? (
              <div className="space-y-4">
                {parsedLyrics.lines.map((line, i) => {
                  if (!line.text) return <div key={i} className="h-3" />;
                  const isActive = parsedLyrics.synced && i === activeLyricIdx;
                  const isPast = parsedLyrics.synced && activeLyricIdx > -1 && i < activeLyricIdx;
                  return (
                    <p
                      key={i}
                      ref={isActive ? activeLineRef : null}
                      onClick={() => line.time !== null && seek(line.time)}
                      className={`text-lg leading-relaxed transition-all duration-300 sm:text-xl ${
                        line.time !== null ? 'cursor-pointer hover:text-amber-200' : ''
                      } ${
                        isActive
                          ? 'scale-[1.02] font-bold text-amber-300 drop-shadow-[0_0_16px_rgba(245,158,11,0.45)]'
                          : isPast
                          ? 'font-medium text-zinc-500'
                          : 'font-medium text-zinc-200'
                      }`}
                    >
                      {line.text}
                    </p>
                  );
                })}
              </div>
            ) : (
              <div className="flex h-full flex-col items-center justify-center text-zinc-500">
                <Mic2 className="mb-3 h-10 w-10 opacity-40" />
                <p className="text-sm">Lời bài hát đang được cập nhật...</p>
              </div>
            )}
          </div>
        )}

        {/* Tab 3: Info */}
        {tab === 'info' && (
          <div className="grid grid-cols-1 gap-4 p-2 sm:grid-cols-2">
            {[
              ['Tên bài hát', currentSong.title],
              ['Nghệ sĩ', currentSong.artistName],
              ['Album', currentSong.albumName],
              ['Thể loại', currentSong.genreName || 'Khác'],
              ['Thời lượng', formatDuration(currentSong.duration)],
              ['Lượt nghe', formatNumber(currentSong.listenCount)],
              ['Chất lượng stream', `${badge.label} (${badge.sub})`],
              ['Hỗ trợ Stem AI', currentSong.hasStems ? 'Có (Beat + Vocal WAV)' : 'Chưa có'],
              ['Phân loại', currentSong.isExclusive ? 'Độc quyền Audiophile' : 'Phổ thông'],
            ].map(([label, val]) => (
              <div key={label} className="rounded-xl border border-white/[0.06] bg-white/[0.03] p-3.5">
                <p className="text-[11px] font-medium uppercase tracking-wider text-zinc-500">{label}</p>
                <p className="mt-1 text-sm font-semibold text-white">{val}</p>
              </div>
            ))}
          </div>
        )}
      </div>
      </div>
    </div>
  );
};
