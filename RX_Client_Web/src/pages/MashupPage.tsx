import React, { useEffect, useMemo, useState } from 'react';
import { Disc3, Mic2, Pause, Play, Sliders, Square, Volume2 } from 'lucide-react';
import { audioEngine } from '../audio/WebAudioEngine';
import { mashupEngine } from '../audio/WebMashupEngine';
import { useApp } from '../context/AppContext';
import { formatDuration } from '../utils/format';

export const MashupPage: React.FC = () => {
  const { songs, notify } = useApp();
  const stemSongs = useMemo(() => songs.filter((s) => s.hasStems && !s.isLocked), [songs]);

  const [beatSongId, setBeatSongId] = useState<number>(0);
  const [vocalSongId, setVocalSongId] = useState<number>(0);
  const [beatVol, setBeatVol] = useState(1.0);
  const [vocalVol, setVocalVol] = useState(1.0);
  const [loading, setLoading] = useState(false);
  const [, setTick] = useState(0);

  useEffect(() => {
    if (stemSongs.length > 0 && beatSongId === 0) {
      setBeatSongId(stemSongs[0].id);
      setVocalSongId((stemSongs[1] || stemSongs[0]).id);
    }
  }, [stemSongs, beatSongId]);

  useEffect(() => {
    const unsub = mashupEngine.subscribe(() => setTick((t) => t + 1));
    return () => {
      unsub();
    };
  }, []);

  const beatSong = stemSongs.find((s) => s.id === beatSongId);
  const vocalSong = stemSongs.find((s) => s.id === vocalSongId);

  const handleMixAndPlay = async () => {
    if (!beatSong?.instrumentalUrl || !vocalSong?.vocalUrl) {
      notify('Vui lòng chọn đủ 2 bài hát có Stem AI!', 'error');
      return;
    }
    // Pause main player to avoid overlapping audio
    audioEngine.pause();
    setLoading(true);
    try {
      await mashupEngine.loadAndPlay(beatSong.instrumentalUrl, vocalSong.vocalUrl);
      notify(`Đang phối Beat "${beatSong.title}" + Vocal "${vocalSong.title}"`, 'success');
    } catch {
      notify('Không thể phát Mashup. Hãy kiểm tra kết nối server.', 'error');
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="space-y-7 pb-12">
      <div>
        <div className="mb-2 inline-flex items-center gap-2 rounded-full border border-sky-400/35 bg-sky-500/15 px-3 py-1 text-[11px] font-bold uppercase tracking-wider text-sky-300">
          <Sliders className="h-3.5 w-3.5" />
          Dual-Deck AI Stem Studio
        </div>
        <h2 className="font-[var(--font-display)] text-3xl font-bold text-white sm:text-4xl">
          Phòng Thí Nghiệm Mashup
        </h2>
        <p className="mt-1.5 text-sm text-zinc-400">
          Kết hợp nhạc nền (Beat) của bài hát này với giọng hát (Vocal) của bài hát khác bằng Web Audio API thời gian thực.
        </p>
      </div>

      {stemSongs.length === 0 ? (
        <div className="glass rounded-3xl p-10 text-center text-sm text-zinc-400">
          Chưa có bài hát nào đã tách Stem (hoặc tài khoản cần gói Audiophile để mở khóa các bản Stem độc quyền).
        </div>
      ) : (
        <>
          <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
            {/* Deck A: Beat */}
            <div className="glass rounded-3xl border border-sky-400/30 p-6">
              <div className="mb-4 flex items-center justify-between">
                <div className="flex items-center gap-2.5">
                  <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-sky-500/20 text-sky-300">
                    <Disc3 className={`h-5 w-5 ${mashupEngine.isPlaying ? 'animate-spin' : ''}`} />
                  </div>
                  <div>
                    <p className="text-[11px] font-bold uppercase tracking-wider text-sky-400">Deck A</p>
                    <h3 className="text-base font-bold text-white">Nhạc nền (Instrumental / Beat)</h3>
                  </div>
                </div>
              </div>

              {beatSong && (
                <div className="mb-4 flex items-center gap-3 rounded-2xl bg-white/[0.04] p-3">
                  <img src={beatSong.thumbnailUrl} alt={beatSong.title} className="h-14 w-14 rounded-xl object-cover" />
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold text-white">{beatSong.title}</p>
                    <p className="truncate text-xs text-zinc-400">{beatSong.artistName}</p>
                  </div>
                </div>
              )}

              <label className="mb-1.5 block text-xs text-zinc-400">Chọn bài hát lấy Beat</label>
              <select
                value={beatSongId}
                onChange={(e) => setBeatSongId(Number(e.target.value))}
                className="w-full rounded-xl border border-white/10 bg-zinc-900 px-3.5 py-2.5 text-sm text-white outline-none focus:border-sky-400"
              >
                {stemSongs.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.title} — {s.artistName}
                  </option>
                ))}
              </select>

              <div className="mt-5">
                <div className="mb-1.5 flex items-center justify-between text-xs text-zinc-300">
                  <span className="flex items-center gap-1.5">
                    <Volume2 className="h-3.5 w-3.5 text-sky-400" />
                    Âm lượng Beat
                  </span>
                  <span className="font-semibold text-sky-300">{Math.round(beatVol * 100)}%</span>
                </div>
                <input
                  type="range"
                  min={0}
                  max={1.5}
                  step={0.01}
                  value={beatVol}
                  onChange={(e) => {
                    const v = Number(e.target.value);
                    setBeatVol(v);
                    mashupEngine.setBeatVolume(v);
                  }}
                  className="cadenza-slider cyan w-full"
                />
              </div>
            </div>

            {/* Deck B: Vocal */}
            <div className="glass rounded-3xl border border-rose-400/30 p-6">
              <div className="mb-4 flex items-center justify-between">
                <div className="flex items-center gap-2.5">
                  <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-rose-500/20 text-rose-300">
                    <Mic2 className="h-5 w-5" />
                  </div>
                  <div>
                    <p className="text-[11px] font-bold uppercase tracking-wider text-rose-400">Deck B</p>
                    <h3 className="text-base font-bold text-white">Giọng hát (Acapella / Vocal)</h3>
                  </div>
                </div>
              </div>

              {vocalSong && (
                <div className="mb-4 flex items-center gap-3 rounded-2xl bg-white/[0.04] p-3">
                  <img src={vocalSong.thumbnailUrl} alt={vocalSong.title} className="h-14 w-14 rounded-xl object-cover" />
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold text-white">{vocalSong.title}</p>
                    <p className="truncate text-xs text-zinc-400">{vocalSong.artistName}</p>
                  </div>
                </div>
              )}

              <label className="mb-1.5 block text-xs text-zinc-400">Chọn bài hát lấy Vocal</label>
              <select
                value={vocalSongId}
                onChange={(e) => setVocalSongId(Number(e.target.value))}
                className="w-full rounded-xl border border-white/10 bg-zinc-900 px-3.5 py-2.5 text-sm text-white outline-none focus:border-rose-400"
              >
                {stemSongs.map((s) => (
                  <option key={s.id} value={s.id}>
                    {s.title} — {s.artistName}
                  </option>
                ))}
              </select>

              <div className="mt-5">
                <div className="mb-1.5 flex items-center justify-between text-xs text-zinc-300">
                  <span className="flex items-center gap-1.5">
                    <Volume2 className="h-3.5 w-3.5 text-rose-400" />
                    Âm lượng Vocal
                  </span>
                  <span className="font-semibold text-rose-300">{Math.round(vocalVol * 100)}%</span>
                </div>
                <input
                  type="range"
                  min={0}
                  max={1.5}
                  step={0.01}
                  value={vocalVol}
                  onChange={(e) => {
                    const v = Number(e.target.value);
                    setVocalVol(v);
                    mashupEngine.setVocalVolume(v);
                  }}
                  className="cadenza-slider rose w-full"
                />
              </div>
            </div>
          </div>

          {/* Master Transport */}
          <div className="glass rounded-3xl p-6">
            <div className="flex flex-col items-center gap-5 sm:flex-row sm:justify-between">
              <div className="flex items-center gap-3">
                <button
                  disabled={loading}
                  onClick={handleMixAndPlay}
                  className="inline-flex items-center gap-2 rounded-full bg-amber-500 px-7 py-3 text-sm font-bold text-zinc-950 transition hover:scale-105 hover:bg-amber-400 disabled:opacity-60"
                >
                  <Play className="h-4 w-4 fill-current" />
                  {loading ? 'Đang nạp Stem...' : 'Trộn & Phát Mashup'}
                </button>
                <button
                  onClick={() => void mashupEngine.togglePlayPause()}
                  className="rounded-full border border-white/15 bg-white/5 p-3 text-white hover:bg-white/10"
                  title="Tạm dừng / Tiếp tục"
                >
                  {mashupEngine.isPlaying ? <Pause className="h-4 w-4" /> : <Play className="h-4 w-4" />}
                </button>
                <button
                  onClick={() => mashupEngine.stop()}
                  className="rounded-full border border-rose-500/30 bg-rose-500/15 p-3 text-rose-300 hover:bg-rose-500/25"
                  title="Dừng hẳn"
                >
                  <Square className="h-4 w-4 fill-current" />
                </button>
              </div>

              <div className="flex w-full max-w-md items-center gap-3">
                <span className="w-10 text-right text-xs tabular-nums text-zinc-400">
                  {formatDuration(mashupEngine.currentTime)}
                </span>
                <input
                  type="range"
                  min={0}
                  max={Math.max(mashupEngine.duration, 1)}
                  step={0.1}
                  value={Math.min(mashupEngine.currentTime, Math.max(mashupEngine.duration, 1))}
                  onChange={(e) => mashupEngine.seek(Number(e.target.value))}
                  className="cadenza-slider flex-1"
                />
                <span className="w-10 text-xs tabular-nums text-zinc-400">
                  {formatDuration(mashupEngine.duration)}
                </span>
              </div>
            </div>
          </div>
        </>
      )}
    </div>
  );
};
