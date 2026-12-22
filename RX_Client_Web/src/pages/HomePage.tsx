import React, { useMemo, useState } from 'react';
import { Crown, Disc3, Lock, Mic2, Play, Sparkles } from 'lucide-react';
import { SongRow } from '../components/SongRow';
import { useApp } from '../context/AppContext';
import { formatDuration } from '../utils/format';

export const HomePage: React.FC = () => {
  const { songs, genres, albums, playSong, setPage, ambientGlowEnabled } = useApp();
  const [selectedGenreId, setSelectedGenreId] = useState<number>(0);

  const featured = useMemo(() => songs.find((s) => s.hasStems && !s.isLocked) || songs[0], [songs]);
  const exclusiveSongs = useMemo(() => songs.filter((s) => s.isExclusive), [songs]);
  const karaokeSongs = useMemo(() => songs.filter((s) => s.hasStems), [songs]);

  const filteredSongs = useMemo(() => {
    if (selectedGenreId === 0) return songs;
    return songs.filter((s) => s.genreId === selectedGenreId);
  }, [songs, selectedGenreId]);

  return (
    <div className="space-y-9 pb-12">
      {/* Hero Spotlight */}
      {featured && (
        <section className="glass relative overflow-hidden rounded-3xl p-7 sm:p-9">
          {ambientGlowEnabled && (
            <div className="pointer-events-none absolute -right-12 -top-12 h-72 w-72 rounded-full bg-amber-500/15 blur-3xl" />
          )}
          <div className="relative flex flex-col gap-6 sm:flex-row sm:items-center">
            <img
              src={featured.thumbnailUrl}
              alt={featured.title}
              className="h-44 w-44 shrink-0 rounded-2xl object-cover shadow-2xl ring-1 ring-white/15"
            />
            <div className="min-w-0 flex-1">
              <div className="mb-3 flex flex-wrap items-center gap-2">
                <span className="inline-flex items-center gap-1 rounded-full border border-amber-400/40 bg-amber-500/20 px-3 py-1 text-[11px] font-bold uppercase tracking-wider text-amber-200">
                  <Sparkles className="h-3 w-3" />
                  Đề xuất hôm nay
                </span>
                {featured.hasStems && (
                  <span className="inline-flex items-center gap-1 rounded-full border border-sky-400/40 bg-sky-500/15 px-3 py-1 text-[11px] font-semibold text-sky-200">
                    <Mic2 className="h-3 w-3" />
                    Hỗ trợ Live Karaoke Stem
                  </span>
                )}
              </div>
              <h2 className="truncate font-[var(--font-display)] text-3xl font-bold text-white sm:text-4xl">
                {featured.title}
              </h2>
              <p className="mt-2 text-sm text-zinc-300">
                {featured.artistName} • {featured.albumName} • {formatDuration(featured.duration)}
              </p>
              <div className="mt-6 flex flex-wrap items-center gap-3">
                <button
                  onClick={() => playSong(featured, songs)}
                  className="inline-flex items-center gap-2 rounded-full bg-amber-500 px-6 py-2.5 text-sm font-bold text-zinc-950 transition hover:scale-105 hover:bg-amber-400"
                >
                  <Play className="h-4 w-4 fill-current" />
                  Phát ngay
                </button>
                <button
                  onClick={() => {
                    void playSong(featured, songs);
                    setPage('now-playing');
                  }}
                  className="inline-flex items-center gap-2 rounded-full border border-white/15 bg-white/5 px-5 py-2.5 text-sm font-medium text-white transition hover:border-sky-400/40 hover:bg-sky-500/15"
                >
                  <Mic2 className="h-4 w-4 text-sky-300" />
                  Mở Karaoke Live
                </button>
              </div>
            </div>
          </div>
        </section>
      )}

      {/* Karaoke Ready Shelf */}
      {karaokeSongs.length > 0 && (
        <section>
          <div className="mb-4 flex items-center justify-between">
            <h3 className="flex items-center gap-2 text-lg font-bold text-white">
              <Mic2 className="h-5 w-5 text-sky-400" />
              Sẵn sàng Karaoke &amp; Mashup AI
            </h3>
            <button
              onClick={() => setPage('mashup')}
              className="text-xs font-semibold text-amber-400 transition hover:text-amber-300"
            >
              Mở phòng Mashup →
            </button>
          </div>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {karaokeSongs.map((song) => (
              <div
                key={song.id}
                onClick={() => playSong(song, karaokeSongs)}
                className="glass-card group flex cursor-pointer items-center gap-4 rounded-2xl p-3.5"
              >
                <div className="relative h-16 w-16 shrink-0 overflow-hidden rounded-xl">
                  <img src={song.thumbnailUrl} alt={song.title} className="h-full w-full object-cover" />
                  <div className="absolute inset-0 flex items-center justify-center bg-black/45 opacity-0 transition group-hover:opacity-100">
                    {song.isLocked ? (
                      <Lock className="h-5 w-5 text-amber-300" />
                    ) : (
                      <Play className="h-6 w-6 fill-amber-400 text-amber-400" />
                    )}
                  </div>
                </div>
                <div className="min-w-0 flex-1">
                  <p className="truncate text-sm font-semibold text-white">{song.title}</p>
                  <p className="truncate text-xs text-zinc-400">{song.artistName}</p>
                  <div className="mt-1.5 flex items-center gap-1.5">
                    <span className="rounded bg-sky-500/20 px-1.5 py-0.5 text-[10px] font-semibold text-sky-300">
                      Beat + Vocal WAV
                    </span>
                    {song.isExclusive && (
                      <span className="rounded bg-amber-500/20 px-1.5 py-0.5 text-[10px] font-semibold text-amber-300">
                        Audiophile
                      </span>
                    )}
                  </div>
                </div>
              </div>
            ))}
          </div>
        </section>
      )}

      {/* Exclusive Audiophile Shelf */}
      {exclusiveSongs.length > 0 && (
        <section>
          <div className="mb-4 flex items-center justify-between">
            <h3 className="flex items-center gap-2 text-lg font-bold text-white">
              <Crown className="h-5 w-5 text-amber-400" />
              Độc quyền Audiophile
            </h3>
            <span className="text-xs text-zinc-400">Lossless 1411 kbps</span>
          </div>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {exclusiveSongs.map((song) => (
              <div
                key={song.id}
                onClick={() => playSong(song, exclusiveSongs)}
                className="glass-card group relative cursor-pointer overflow-hidden rounded-2xl p-4"
              >
                <div className="flex items-center gap-4">
                  <img
                    src={song.thumbnailUrl}
                    alt={song.title}
                    className="h-16 w-16 shrink-0 rounded-xl object-cover ring-1 ring-amber-400/35"
                  />
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm font-bold text-amber-100">{song.title}</p>
                    <p className="truncate text-xs text-zinc-400">{song.artistName}</p>
                    <p className="mt-1 text-[11px] font-medium text-amber-400">
                      {song.isLocked ? '🔒 Cần gói Audiophile' : '✓ Đã mở khóa Lossless'}
                    </p>
                  </div>
                </div>
              </div>
            ))}
          </div>
        </section>
      )}

      {/* Albums Shelf */}
      {albums.length > 0 && (
        <section>
          <h3 className="mb-4 flex items-center gap-2 text-lg font-bold text-white">
            <Disc3 className="h-5 w-5 text-amber-400" />
            Album nổi bật
          </h3>
          <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 lg:grid-cols-4">
            {albums.map((album) => (
              <div
                key={album.id}
                onClick={() => {
                  if (album.songs && album.songs.length > 0) {
                    void playSong(album.songs[0], album.songs);
                  }
                }}
                className="glass-card group cursor-pointer rounded-2xl p-3.5"
              >
                <div className="relative aspect-square overflow-hidden rounded-xl bg-zinc-800">
                  <img
                    src={album.coverImageUrl}
                    alt={album.title}
                    className="h-full w-full object-cover transition duration-300 group-hover:scale-105"
                  />
                  <button className="absolute bottom-2.5 right-2.5 flex h-10 w-10 translate-y-2 items-center justify-center rounded-full bg-amber-400 text-zinc-950 opacity-0 shadow-xl transition group-hover:translate-y-0 group-hover:opacity-100">
                    <Play className="ml-0.5 h-4 w-4 fill-current" />
                  </button>
                </div>
                <p className="mt-3 truncate text-sm font-semibold text-white">{album.title}</p>
                <p className="truncate text-xs text-zinc-400">
                  {album.artistName} • {album.songCount} bài
                </p>
              </div>
            ))}
          </div>
        </section>
      )}

      {/* Genre Pills + Full Catalog */}
      <section>
        <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
          <h3 className="text-lg font-bold text-white">Khám phá bài hát</h3>
          <div className="flex flex-wrap gap-2">
            <button
              onClick={() => setSelectedGenreId(0)}
              className={`rounded-full px-3.5 py-1.5 text-xs font-medium transition ${
                selectedGenreId === 0
                  ? 'bg-amber-500 text-zinc-950'
                  : 'border border-white/10 bg-white/[0.04] text-zinc-300 hover:bg-white/10'
              }`}
            >
              Tất cả ({songs.length})
            </button>
            {genres.map((g) => (
              <button
                key={g.id}
                onClick={() => setSelectedGenreId(g.id)}
                className={`rounded-full px-3.5 py-1.5 text-xs font-medium transition ${
                  selectedGenreId === g.id
                    ? 'bg-amber-500 text-zinc-950'
                    : 'border border-white/10 bg-white/[0.04] text-zinc-300 hover:bg-white/10'
                }`}
              >
                {g.name} ({g.songCount})
              </button>
            ))}
          </div>
        </div>

        <div className="glass rounded-2xl p-2">
          {filteredSongs.map((song, idx) => (
            <SongRow key={song.id} song={song} index={idx} queueContext={filteredSongs} />
          ))}
          {filteredSongs.length === 0 && (
            <p className="py-10 text-center text-sm text-zinc-500">Không có bài hát nào trong thể loại này.</p>
          )}
        </div>
      </section>
    </div>
  );
};
