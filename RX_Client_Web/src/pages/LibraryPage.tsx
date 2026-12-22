import React, { useState } from 'react';
import { Disc3, Globe, Lock, Plus, Trash2 } from 'lucide-react';
import { api } from '../api/client';
import { useApp } from '../context/AppContext';

export const LibraryPage: React.FC = () => {
  const { playlists, refreshPlaylists, openPlaylist, notify } = useApp();
  const [creating, setCreating] = useState(false);
  const [name, setName] = useState('');
  const [isPublic, setIsPublic] = useState(true);
  const [busy, setBusy] = useState(false);

  const handleCreate = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!name.trim()) return;
    setBusy(true);
    try {
      const created = await api.createPlaylist(name.trim(), isPublic);
      await refreshPlaylists();
      setName('');
      setCreating(false);
      notify(`Đã tạo playlist "${created.name}"`, 'success');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi tạo playlist.', 'error');
    } finally {
      setBusy(false);
    }
  };

  const handleDelete = async (e: React.MouseEvent, id: number, plName: string) => {
    e.stopPropagation();
    if (!window.confirm(`Xóa playlist "${plName}"?`)) return;
    try {
      await api.deletePlaylist(id);
      await refreshPlaylists();
      notify(`Đã xóa playlist "${plName}"`, 'info');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi xóa playlist.', 'error');
    }
  };

  return (
    <div className="space-y-6 pb-12">
      <div className="flex items-center justify-between gap-4">
        <div>
          <h2 className="font-[var(--font-display)] text-3xl font-bold text-white">Thư viện cá nhân</h2>
          <p className="mt-1 text-sm text-zinc-400">Quản lý các danh sách phát yêu thích của bạn</p>
        </div>
        <button
          onClick={() => setCreating(true)}
          className="inline-flex items-center gap-2 rounded-full bg-amber-500 px-5 py-2.5 text-sm font-bold text-zinc-950 transition hover:scale-105 hover:bg-amber-400"
        >
          <Plus className="h-4 w-4" />
          Tạo Playlist mới
        </button>
      </div>

      {/* Create Modal */}
      {creating && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 p-4 backdrop-blur-sm">
          <form onSubmit={handleCreate} className="glass w-full max-w-md space-y-4 rounded-2xl p-6 shadow-2xl">
            <h3 className="text-lg font-bold text-white">Tạo Playlist mới</h3>
            <div>
              <label className="mb-1.5 block text-xs font-medium text-zinc-300">Tên Playlist</label>
              <input
                autoFocus
                required
                value={name}
                onChange={(e) => setName(e.target.value)}
                placeholder="Ví dụ: Đêm Nhạc Lossless"
                className="w-full rounded-xl border border-white/10 bg-white/[0.06] px-4 py-2.5 text-sm text-white outline-none focus:border-amber-500/60"
              />
            </div>
            <label className="flex items-center gap-2.5 text-xs text-zinc-300">
              <input
                type="checkbox"
                checked={isPublic}
                onChange={(e) => setIsPublic(e.target.checked)}
                className="h-4 w-4 accent-amber-500"
              />
              Hiển thị công khai playlist này
            </label>
            <div className="flex justify-end gap-2 pt-2">
              <button
                type="button"
                onClick={() => setCreating(false)}
                className="rounded-xl border border-white/10 px-4 py-2 text-xs font-medium text-zinc-300 hover:bg-white/5"
              >
                Hủy
              </button>
              <button
                disabled={busy}
                className="rounded-xl bg-amber-500 px-5 py-2 text-xs font-bold text-zinc-950 hover:bg-amber-400 disabled:opacity-60"
              >
                {busy ? 'Đang tạo...' : 'Tạo Playlist'}
              </button>
            </div>
          </form>
        </div>
      )}

      {/* Playlist Cards Grid */}
      {playlists.length > 0 ? (
        <div className="grid grid-cols-2 gap-5 sm:grid-cols-3 lg:grid-cols-4">
          {playlists.map((pl) => (
            <div
              key={pl.id}
              onClick={() => openPlaylist(pl.id)}
              className="glass-card group relative cursor-pointer rounded-2xl p-3.5"
            >
              <div className="relative aspect-square overflow-hidden rounded-xl bg-zinc-800">
                {pl.coverUrl ? (
                  <img
                    src={pl.coverUrl}
                    alt={pl.name}
                    className="h-full w-full object-cover transition duration-300 group-hover:scale-105"
                  />
                ) : (
                  <div className="flex h-full w-full items-center justify-center border border-amber-500/20 bg-[#16161F]">
                    <Disc3 className="h-14 w-14 text-amber-400/70" />
                  </div>
                )}
                <button
                  onClick={(e) => handleDelete(e, pl.id, pl.name)}
                  className="absolute right-2.5 top-2.5 rounded-lg bg-black/60 p-1.5 text-zinc-300 opacity-0 transition hover:bg-rose-500 hover:text-white group-hover:opacity-100"
                  title="Xóa playlist"
                >
                  <Trash2 className="h-3.5 w-3.5" />
                </button>
              </div>
              <p className="mt-3 truncate text-sm font-semibold text-white">{pl.name}</p>
              <div className="mt-1 flex items-center gap-1.5 text-xs text-zinc-400">
                {pl.isPublic ? <Globe className="h-3 w-3" /> : <Lock className="h-3 w-3" />}
                <span>{pl.songCount} bài hát</span>
              </div>
            </div>
          ))}
        </div>
      ) : (
        <div className="glass flex flex-col items-center justify-center rounded-2xl py-16 text-zinc-400">
          <Disc3 className="mb-3 h-12 w-12 text-zinc-600" />
          <p className="text-sm font-medium">Bạn chưa có playlist nào.</p>
          <p className="mt-1 text-xs text-zinc-500">Nhấn "Tạo Playlist mới" để bắt đầu lưu trữ những bản nhạc yêu thích.</p>
        </div>
      )}
    </div>
  );
};
