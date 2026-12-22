import React, { useState } from 'react';
import { Crown, ListPlus, Lock, Mic2, Pause, Play, Trash2 } from 'lucide-react';
import { api } from '../api/client';
import { useApp } from '../context/AppContext';
import { SongDto } from '../types';
import { formatDuration, formatNumber } from '../utils/format';

interface SongRowProps {
  song: SongDto;
  index: number;
  queueContext?: SongDto[];
  onRemove?: () => void;
  showAlbum?: boolean;
}

export const SongRow: React.FC<SongRowProps> = ({
  song,
  index,
  queueContext,
  onRemove,
  showAlbum = true,
}) => {
  const { currentSong, isPlaying, playSong, togglePlay, playlists, refreshPlaylists, notify } = useApp();
  const [menuOpen, setMenuOpen] = useState(false);

  const isCurrent = currentSong?.id === song.id;

  const handlePlay = async () => {
    if (isCurrent) {
      await togglePlay();
    } else {
      await playSong(song, queueContext);
    }
  };

  const handleAddToPlaylist = async (playlistId: number, playlistName: string) => {
    setMenuOpen(false);
    try {
      const res = await api.addSongToPlaylist(playlistId, song.id);
      notify(res.message || `Đã thêm vào "${playlistName}"`, 'success');
      await refreshPlaylists();
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi thêm bài hát vào playlist.', 'error');
    }
  };

  return (
    <div
      className={`group relative flex items-center gap-4 rounded-xl px-3 py-2.5 transition-colors ${
        isCurrent
          ? 'bg-amber-500/12 border border-amber-500/30'
          : 'border border-transparent hover:bg-white/[0.045]'
      }`}
    >
      {/* Index / Play button */}
      <button
        onClick={handlePlay}
        className="flex h-8 w-8 shrink-0 items-center justify-center rounded-lg text-sm text-zinc-400 transition hover:text-amber-400"
        title={song.isLocked ? 'Cần gói Audiophile' : isCurrent && isPlaying ? 'Tạm dừng' : 'Phát'}
      >
        {song.isLocked ? (
          <Lock className="h-4 w-4 text-amber-400/80" />
        ) : isCurrent && isPlaying ? (
          <Pause className="h-4 w-4 fill-amber-400 text-amber-400" />
        ) : (
          <>
            <span className={`group-hover:hidden ${isCurrent ? 'font-semibold text-amber-400' : ''}`}>
              {index + 1}
            </span>
            <Play className="hidden h-4 w-4 fill-current group-hover:block" />
          </>
        )}
      </button>

      {/* Thumbnail */}
      <div
        onClick={handlePlay}
        className="relative h-11 w-11 shrink-0 cursor-pointer overflow-hidden rounded-lg bg-zinc-800 ring-1 ring-white/10"
      >
        <img src={song.thumbnailUrl} alt={song.title} className="h-full w-full object-cover" />
      </div>

      {/* Title & artist */}
      <div onClick={handlePlay} className="min-w-0 flex-1 cursor-pointer">
        <div className="flex items-center gap-2">
          <p className={`truncate text-sm font-medium ${isCurrent ? 'text-amber-300' : 'text-zinc-100'}`}>
            {song.title}
          </p>
          {song.isExclusive && (
            <span className="inline-flex shrink-0 items-center gap-1 rounded-full border border-amber-400/35 bg-amber-500/15 px-2 py-0.5 text-[10px] font-semibold uppercase tracking-wide text-amber-300">
              <Crown className="h-2.5 w-2.5" />
              Độc quyền
            </span>
          )}
          {song.hasStems && (
            <span className="inline-flex shrink-0 items-center gap-1 rounded-full border border-sky-400/35 bg-sky-500/15 px-2 py-0.5 text-[10px] font-semibold uppercase tracking-wide text-sky-300">
              <Mic2 className="h-2.5 w-2.5" />
              Karaoke AI
            </span>
          )}
        </div>
        <p className="truncate text-xs text-zinc-400">
          {song.artistName}
          {song.genreName ? ` • ${song.genreName}` : ''}
        </p>
      </div>

      {/* Album */}
      {showAlbum && (
        <div className="hidden w-44 truncate text-xs text-zinc-500 lg:block">{song.albumName}</div>
      )}

      {/* Listens */}
      <div className="hidden w-16 text-right text-xs text-zinc-500 md:block">
        {formatNumber(song.listenCount)}
      </div>

      {/* Duration */}
      <div className="w-12 text-right text-xs tabular-nums text-zinc-400">
        {formatDuration(song.duration)}
      </div>

      {/* Actions */}
      <div className="relative flex items-center gap-1">
        <button
          onClick={() => setMenuOpen((o) => !o)}
          className="rounded-lg p-1.5 text-zinc-400 opacity-70 transition hover:bg-white/10 hover:text-white group-hover:opacity-100"
          title="Thêm vào Playlist"
        >
          <ListPlus className="h-4 w-4" />
        </button>

        {menuOpen && (
          <>
            <div className="fixed inset-0 z-30" onClick={() => setMenuOpen(false)} />
            <div className="glass absolute right-0 top-9 z-40 w-56 rounded-xl p-1.5 shadow-2xl">
              <p className="px-2.5 py-1.5 text-[11px] font-semibold uppercase tracking-wider text-zinc-400">
                Thêm vào Playlist
              </p>
              {playlists.length === 0 ? (
                <p className="px-2.5 py-2 text-xs text-zinc-500">Chưa có playlist nào.</p>
              ) : (
                playlists.map((pl) => (
                  <button
                    key={pl.id}
                    onClick={() => handleAddToPlaylist(pl.id, pl.name)}
                    className="flex w-full items-center justify-between rounded-lg px-2.5 py-2 text-left text-xs text-zinc-200 transition hover:bg-amber-500/15 hover:text-amber-200"
                  >
                    <span className="truncate">{pl.name}</span>
                    <span className="ml-2 text-[10px] text-zinc-500">{pl.songCount}</span>
                  </button>
                ))
              )}
            </div>
          </>
        )}

        {onRemove && (
          <button
            onClick={onRemove}
            className="rounded-lg p-1.5 text-zinc-400 opacity-70 transition hover:bg-rose-500/15 hover:text-rose-400 group-hover:opacity-100"
            title="Gỡ bài hát"
          >
            <Trash2 className="h-4 w-4" />
          </button>
        )}
      </div>
    </div>
  );
};
