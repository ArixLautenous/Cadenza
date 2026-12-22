import React, { useCallback, useEffect, useState } from 'react';
import { ArrowLeft, Disc3, Play, Plus, Shuffle, Trash2 } from 'lucide-react';
import { api } from '../api/client';
import { SongRow } from '../components/SongRow';
import { useApp } from '../context/AppContext';
import { PlaylistDetailDto } from '../types';

export const PlaylistDetailPage: React.FC = () => {
  const { selectedPlaylistId, setPage, playSong, songs: allSongs, refreshPlaylists, notify } = useApp();
  const [detail, setDetail] = useState<PlaylistDetailDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [adding, setAdding] = useState(false);

  const load = useCallback(async () => {
    if (!selectedPlaylistId) return;
    setLoading(true);
    try {
      const d = await api.getPlaylist(selectedPlaylistId);
      setDetail(d);
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Không tải được playlist.', 'error');
      setPage('library');
    } finally {
      setLoading(false);
    }
  }, [notify, selectedPlaylistId, setPage]);

  useEffect(() => {
    void load();
  }, [load]);

  const handleRemoveSong = async (songId: number) => {
    if (!detail) return;
    try {
      await api.removeSongFromPlaylist(detail.id, songId);
      await Promise.all([load(), refreshPlaylists()]);
      notify('Đã gỡ bài hát khỏi playlist.', 'info');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi gỡ bài hát.', 'error');
    }
  };

  const handleAddSong = async (songId: number) => {
    if (!detail) return;
    try {
      await api.addSongToPlaylist(detail.id, songId);
      await Promise.all([load(), refreshPlaylists()]);
      notify('Đã thêm bài hát vào playlist!', 'success');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi thêm bài hát.', 'error');
    }
  };

  const handleDeletePlaylist = async () => {
    if (!detail || !window.confirm(`Xóa playlist "${detail.name}"?`)) return;
    try {
      await api.deletePlaylist(detail.id);
      await refreshPlaylists();
      notify('Đã xóa playlist.', 'info');
      setPage('library');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi xóa playlist.', 'error');
    }
  };

  if (loading || !detail) {
    return <p className="py-12 text-center text-sm text-zinc-400">Đang tải playlist...</p>;
  }

  const existingIds = new Set(detail.songs.map((s) => s.id));
  const availableToAdd = allSongs.filter((s) => !existingIds.has(s.id));

  return (
    <div className="space-y-6 pb-12">
      <button
        onClick={() => setPage('library')}
        className="inline-flex items-center gap-2 text-xs font-medium text-zinc-400 transition hover:text-amber-300"
      >
        <ArrowLeft className="h-4 w-4" />
        Quay lại Thư viện
      </button>

      {/* Header */}
      <div className="glass flex flex-col gap-6 rounded-3xl p-6 sm:flex-row sm:items-end">
        <div className="h-40 w-40 shrink-0 overflow-hidden rounded-2xl bg-zinc-800 shadow-2xl ring-1 ring-white/10">
          {detail.coverUrl ? (
            <img src={detail.coverUrl} alt={detail.name} className="h-full w-full object-cover" />
          ) : (
            <div className="flex h-full w-full items-center justify-center border border-amber-500/20 bg-[#16161F]">
              <Disc3 className="h-16 w-16 text-amber-400/70" />
            </div>
          )}
        </div>
        <div className="min-w-0 flex-1">
          <p className="text-[11px] font-semibold uppercase tracking-[0.2em] text-amber-300">Playlist</p>
          <h2 className="mt-1 truncate font-[var(--font-display)] text-3xl font-bold text-white sm:text-4xl">
            {detail.name}
          </h2>
          <p className="mt-2 text-sm text-zinc-400">
            {detail.isPublic ? 'Công khai' : 'Riêng tư'} • {detail.songs.length} bài hát
          </p>
          <div className="mt-5 flex flex-wrap items-center gap-3">
            <button
              disabled={detail.songs.length === 0}
              onClick={() => detail.songs[0] && playSong(detail.songs[0], detail.songs)}
              className="inline-flex items-center gap-2 rounded-full bg-amber-500 px-6 py-2.5 text-sm font-bold text-zinc-950 transition hover:bg-amber-400 disabled:opacity-50"
            >
              <Play className="h-4 w-4 fill-current" />
              Phát tất cả
            </button>
            <button
              disabled={detail.songs.length === 0}
              onClick={() => {
                const shuffled = [...detail.songs].sort(() => Math.random() - 0.5);
                if (shuffled[0]) void playSong(shuffled[0], shuffled);
              }}
              className="inline-flex items-center gap-2 rounded-full border border-white/15 bg-white/5 px-5 py-2.5 text-sm font-medium text-white hover:bg-white/10 disabled:opacity-50"
            >
              <Shuffle className="h-4 w-4" />
              Ngẫu nhiên
            </button>
            <button
              onClick={() => setAdding(true)}
              className="inline-flex items-center gap-2 rounded-full border border-amber-400/35 bg-amber-500/10 px-4 py-2.5 text-xs font-semibold text-amber-200 hover:bg-amber-500/20"
            >
              <Plus className="h-4 w-4" />
              Thêm bài hát
            </button>
            <button
              onClick={handleDeletePlaylist}
              className="rounded-full border border-rose-500/30 bg-rose-500/10 p-2.5 text-rose-300 hover:bg-rose-500/20"
              title="Xóa playlist"
            >
              <Trash2 className="h-4 w-4" />
            </button>
          </div>
        </div>
      </div>

      {/* Add songs modal */}
      {adding && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 p-4 backdrop-blur-sm">
          <div className="glass flex max-h-[80vh] w-full max-w-lg flex-col rounded-2xl p-5 shadow-2xl">
            <div className="mb-3 flex items-center justify-between">
              <h3 className="text-base font-bold text-white">Thêm bài hát vào "{detail.name}"</h3>
              <button onClick={() => setAdding(false)} className="text-xs text-zinc-400 hover:text-white">
                Đóng
              </button>
            </div>
            <div className="flex-1 space-y-1.5 overflow-y-auto pr-1">
              {availableToAdd.map((song) => (
                <div
                  key={song.id}
                  className="flex items-center gap-3 rounded-xl px-2.5 py-2 hover:bg-white/[0.05]"
                >
                  <img src={song.thumbnailUrl} alt={song.title} className="h-10 w-10 rounded-lg object-cover" />
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm font-medium text-white">{song.title}</p>
                    <p className="truncate text-xs text-zinc-400">{song.artistName}</p>
                  </div>
                  <button
                    onClick={() => handleAddSong(song.id)}
                    className="rounded-lg bg-amber-500/20 px-3 py-1.5 text-xs font-semibold text-amber-300 hover:bg-amber-500 hover:text-zinc-950"
                  >
                    Thêm
                  </button>
                </div>
              ))}
              {availableToAdd.length === 0 && (
                <p className="py-8 text-center text-xs text-zinc-500">Tất cả bài hát đã nằm trong playlist này.</p>
              )}
            </div>
          </div>
        </div>
      )}

      {/* Song List */}
      <div className="glass rounded-2xl p-2">
        {detail.songs.map((song, i) => (
          <SongRow
            key={song.id}
            song={song}
            index={i}
            queueContext={detail.songs}
            onRemove={() => handleRemoveSong(song.id)}
          />
        ))}
        {detail.songs.length === 0 && (
          <p className="py-12 text-center text-sm text-zinc-500">
            Playlist chưa có bài hát nào. Nhấn "Thêm bài hát" để chọn nhạc nhé!
          </p>
        )}
      </div>
    </div>
  );
};
