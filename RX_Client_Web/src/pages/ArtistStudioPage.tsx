import React, { useState } from 'react';
import {
  Crown,
  Disc3,
  Edit3,
  Headphones,
  ImagePlus,
  Music2,
  Save,
  Sparkles,
  Trash2,
  Upload,
  Users,
} from 'lucide-react';
import { api } from '../api/client';
import { useApp } from '../context/AppContext';
import { SongDto } from '../types';
import { formatDuration, formatNumber } from '../utils/format';

export const ArtistStudioPage: React.FC = () => {
  const { profile, genres, refreshProfile, notify } = useApp();

  // Bio state
  const [bio, setBio] = useState(profile?.bio || '');
  const [savingBio, setSavingBio] = useState(false);

  // Upload Song state
  const [title, setTitle] = useState('');
  const [genreId, setGenreId] = useState(genres[0]?.id || 1);
  const [albumId, setAlbumId] = useState<number>(0);
  const [isExclusive, setIsExclusive] = useState(false);
  const [lyrics, setLyrics] = useState('');
  const [audioFile, setAudioFile] = useState<File | null>(null);
  const [coverFile, setCoverFile] = useState<File | null>(null);
  const [uploading, setUploading] = useState(false);

  // Create Album state
  const [albumTitle, setAlbumTitle] = useState('');
  const [albumCover, setAlbumCover] = useState<File | null>(null);
  const [creatingAlbum, setCreatingAlbum] = useState(false);

  // Edit Song Modal state
  const [editing, setEditing] = useState<SongDto | null>(null);
  const [editTitle, setEditTitle] = useState('');
  const [editGenreId, setEditGenreId] = useState(1);
  const [editAlbumId, setEditAlbumId] = useState(0);
  const [editExclusive, setEditExclusive] = useState(false);
  const [editLyrics, setEditLyrics] = useState('');

  if (!profile?.isArtist) {
    return (
      <div className="glass rounded-3xl p-12 text-center">
        <Sparkles className="mx-auto mb-3 h-10 w-10 text-amber-400" />
        <h2 className="text-xl font-bold text-white">Khu vực dành cho Nghệ sĩ</h2>
        <p className="mt-2 text-sm text-zinc-400">
          Hãy đăng ký tài khoản vai trò Producer / Ca sĩ / Nhạc sĩ để mở khóa Cadenza Artist Studio.
        </p>
      </div>
    );
  }

  const handleSaveBio = async () => {
    setSavingBio(true);
    try {
      await api.updateBio(bio);
      await refreshProfile();
      notify('Đã cập nhật tiểu sử nghệ sĩ!', 'success');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi cập nhật tiểu sử.', 'error');
    } finally {
      setSavingBio(false);
    }
  };

  const handleUploadSong = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!audioFile) {
      notify('Vui lòng chọn file âm thanh.', 'error');
      return;
    }
    setUploading(true);
    try {
      const fd = new FormData();
      fd.append('Title', title.trim());
      fd.append('GenreId', String(genreId));
      if (albumId > 0) fd.append('AlbumId', String(albumId));
      fd.append('IsExclusive', String(isExclusive));
      if (lyrics.trim()) fd.append('Lyrics', lyrics.trim());
      fd.append('AudioFile', audioFile);
      if (coverFile) fd.append('ImageFile', coverFile);

      await api.uploadSong(fd);
      await refreshProfile();
      setTitle('');
      setLyrics('');
      setAudioFile(null);
      setCoverFile(null);
      setIsExclusive(false);
      notify('Upload bài hát thành công! Hệ thống đang xử lý đa chất lượng.', 'success');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi tải lên bài hát.', 'error');
    } finally {
      setUploading(false);
    }
  };

  const handleCreateAlbum = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!albumTitle.trim()) return;
    setCreatingAlbum(true);
    try {
      await api.createAlbum(albumTitle.trim(), albumCover);
      await refreshProfile();
      setAlbumTitle('');
      setAlbumCover(null);
      notify('Đã tạo Album mới!', 'success');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi tạo Album.', 'error');
    } finally {
      setCreatingAlbum(false);
    }
  };

  const openEdit = (s: SongDto) => {
    setEditing(s);
    setEditTitle(s.title);
    setEditGenreId(s.genreId || 1);
    setEditAlbumId(s.albumId || 0);
    setEditExclusive(s.isExclusive);
    setEditLyrics(s.lyrics || '');
  };

  const handleSaveEdit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!editing) return;
    try {
      await api.updateSong(editing.id, {
        title: editTitle.trim(),
        genreId: editGenreId,
        albumId: editAlbumId > 0 ? editAlbumId : null,
        isExclusive: editExclusive,
        lyrics: editLyrics,
      });
      await refreshProfile();
      setEditing(null);
      notify('Đã lưu chỉnh sửa bài hát!', 'success');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi cập nhật bài hát.', 'error');
    }
  };

  const handleDeleteSong = async (s: SongDto) => {
    if (!window.confirm(`Xóa vĩnh viễn bài hát "${s.title}"?`)) return;
    try {
      await api.deleteSong(s.id);
      await refreshProfile();
      notify('Đã xóa bài hát.', 'info');
    } catch (err) {
      notify(err instanceof Error ? err.message : 'Lỗi xóa bài hát.', 'error');
    }
  };

  return (
    <div className="space-y-8 pb-12">
      <div>
        <h2 className="font-[var(--font-display)] text-3xl font-bold text-white sm:text-4xl">
          Artist Studio
        </h2>
        <p className="mt-1 text-sm text-zinc-400">
          Quản lý sản phẩm âm nhạc, album, lời bài hát (.lrc) và hồ sơ nghệ sĩ của bạn.
        </p>
      </div>

      {/* Analytics Cards */}
      <div className="grid grid-cols-2 gap-4 lg:grid-cols-4">
        {[
          { label: 'Người theo dõi', value: formatNumber(profile.followersCount), icon: Users },
          { label: 'Tổng lượt nghe', value: formatNumber(profile.totalListens), icon: Headphones },
          { label: 'Bài hát đã đăng', value: String(profile.uploadedSongs.length), icon: Music2 },
          { label: 'Album', value: String(profile.albums.length), icon: Disc3 },
        ].map(({ label, value, icon: Icon }) => (
          <div key={label} className="glass rounded-2xl p-4">
            <div className="flex items-center justify-between text-zinc-400">
              <span className="text-xs font-medium">{label}</span>
              <Icon className="h-4 w-4 text-amber-400" />
            </div>
            <p className="mt-2 text-2xl font-bold text-white">{value}</p>
          </div>
        ))}
      </div>

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-3">
        {/* Upload Song Form */}
        <form onSubmit={handleUploadSong} className="glass space-y-4 rounded-3xl p-6 lg:col-span-2">
          <h3 className="flex items-center gap-2 text-lg font-bold text-white">
            <Upload className="h-5 w-5 text-amber-400" />
            Đăng tải bài hát mới
          </h3>
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <div>
              <label className="mb-1 block text-xs text-zinc-300">Tên bài hát *</label>
              <input
                required
                value={title}
                onChange={(e) => setTitle(e.target.value)}
                placeholder="Nhập tên tác phẩm"
                className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-3.5 py-2 text-sm text-white outline-none focus:border-amber-400"
              />
            </div>
            <div>
              <label className="mb-1 block text-xs text-zinc-300">Thể loại</label>
              <select
                value={genreId}
                onChange={(e) => setGenreId(Number(e.target.value))}
                className="w-full rounded-xl border border-white/10 bg-zinc-900 px-3.5 py-2 text-sm text-white outline-none focus:border-amber-400"
              >
                {genres.map((g) => (
                  <option key={g.id} value={g.id}>{g.name}</option>
                ))}
              </select>
            </div>
            <div>
              <label className="mb-1 block text-xs text-zinc-300">Thuộc Album</label>
              <select
                value={albumId}
                onChange={(e) => setAlbumId(Number(e.target.value))}
                className="w-full rounded-xl border border-white/10 bg-zinc-900 px-3.5 py-2 text-sm text-white outline-none focus:border-amber-400"
              >
                <option value={0}>Đĩa đơn (Single)</option>
                {profile.albums.map((a) => (
                  <option key={a.id} value={a.id}>{a.title}</option>
                ))}
              </select>
            </div>
            <div className="flex items-end pb-2">
              <label className="flex cursor-pointer items-center gap-2 text-xs text-amber-200">
                <input
                  type="checkbox"
                  checked={isExclusive}
                  onChange={(e) => setIsExclusive(e.target.checked)}
                  className="h-4 w-4 accent-amber-500"
                />
                <Crown className="h-3.5 w-3.5 text-amber-400" />
                Nội dung độc quyền Audiophile
              </label>
            </div>
          </div>

          {/* Drag & drop file inputs */}
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <label className="flex cursor-pointer flex-col items-center justify-center rounded-2xl border border-dashed border-amber-400/35 bg-amber-500/[0.04] p-5 text-center transition hover:bg-amber-500/[0.09]">
              <Music2 className="mb-2 h-6 w-6 text-amber-400" />
              <span className="text-xs font-semibold text-white">
                {audioFile ? audioFile.name : 'Chọn file nhạc (.mp3, .flac, .wav, .m4a)'}
              </span>
              <input
                type="file"
                accept="audio/*"
                className="hidden"
                onChange={(e) => setAudioFile(e.target.files?.[0] || null)}
              />
            </label>
            <label className="flex cursor-pointer flex-col items-center justify-center rounded-2xl border border-dashed border-white/20 bg-white/[0.03] p-5 text-center transition hover:border-amber-400/35">
              <ImagePlus className="mb-2 h-6 w-6 text-zinc-300" />
              <span className="text-xs font-semibold text-zinc-200">
                {coverFile ? coverFile.name : 'Chọn ảnh bìa (tùy chọn)'}
              </span>
              <input
                type="file"
                accept="image/*"
                className="hidden"
                onChange={(e) => setCoverFile(e.target.files?.[0] || null)}
              />
            </label>
          </div>

          <div>
            <label className="mb-1 block text-xs text-zinc-300">Lời bài hát (Hỗ trợ định dạng .lrc `[00:12.00] ...`)</label>
            <textarea
              rows={3}
              value={lyrics}
              onChange={(e) => setLyrics(e.target.value)}
              placeholder="[00:05.00] Nhập lời bài hát hoặc để trống..."
              className="w-full rounded-xl border border-white/10 bg-white/[0.04] p-3 text-xs text-white outline-none focus:border-amber-400"
            />
          </div>

          <button
            disabled={uploading}
            className="inline-flex items-center gap-2 rounded-xl bg-amber-500 px-6 py-2.5 text-sm font-bold text-zinc-950 transition hover:bg-amber-400 disabled:opacity-60"
          >
            <Upload className="h-4 w-4" />
            {uploading ? 'Đang tải & mã hóa...' : 'Phát hành bài hát'}
          </button>
        </form>

        {/* Right Stack: Create Album & Bio */}
        <div className="space-y-6">
          <form onSubmit={handleCreateAlbum} className="glass space-y-3 rounded-3xl p-5">
            <h3 className="flex items-center gap-2 text-base font-bold text-white">
              <Disc3 className="h-4.5 w-4.5 text-amber-400" />
              Tạo Album mới
            </h3>
            <input
              required
              value={albumTitle}
              onChange={(e) => setAlbumTitle(e.target.value)}
              placeholder="Tên Album"
              className="w-full rounded-xl border border-white/10 bg-white/[0.05] px-3.5 py-2 text-sm text-white outline-none focus:border-amber-400"
            />
            <label className="flex cursor-pointer items-center justify-center gap-2 rounded-xl border border-dashed border-white/20 px-3 py-2.5 text-xs text-zinc-300 hover:border-amber-400/40">
              <ImagePlus className="h-4 w-4" />
              <span className="truncate">{albumCover ? albumCover.name : 'Ảnh bìa Album (tùy chọn)'}</span>
              <input
                type="file"
                accept="image/*"
                className="hidden"
                onChange={(e) => setAlbumCover(e.target.files?.[0] || null)}
              />
            </label>
            <button
              disabled={creatingAlbum}
              className="w-full rounded-xl border border-amber-400/40 bg-amber-500/15 py-2 text-xs font-bold text-amber-200 hover:bg-amber-500 hover:text-zinc-950"
            >
              {creatingAlbum ? 'Đang tạo...' : 'Tạo Album'}
            </button>
          </form>

          <div className="glass space-y-3 rounded-3xl p-5">
            <h3 className="text-base font-bold text-white">Tiểu sử nghệ sĩ (Bio)</h3>
            <textarea
              rows={4}
              value={bio}
              onChange={(e) => setBio(e.target.value)}
              className="w-full rounded-xl border border-white/10 bg-white/[0.04] p-3 text-xs text-white outline-none focus:border-amber-400"
            />
            <button
              disabled={savingBio}
              onClick={handleSaveBio}
              className="inline-flex w-full items-center justify-center gap-2 rounded-xl bg-white/10 py-2 text-xs font-semibold text-white hover:bg-white/20 disabled:opacity-60"
            >
              <Save className="h-3.5 w-3.5" />
              {savingBio ? 'Đang lưu...' : 'Lưu tiểu sử'}
            </button>
          </div>
        </div>
      </div>

      {/* Uploaded Songs Management */}
      <div className="glass rounded-3xl p-5">
        <h3 className="mb-4 text-lg font-bold text-white">
          Bài hát đã phát hành ({profile.uploadedSongs.length})
        </h3>
        <div className="space-y-2">
          {profile.uploadedSongs.map((s) => (
            <div
              key={s.id}
              className="flex flex-wrap items-center gap-3 rounded-xl border border-white/[0.06] bg-white/[0.025] p-3"
            >
              <img src={s.thumbnailUrl} alt={s.title} className="h-12 w-12 rounded-lg object-cover" />
              <div className="min-w-0 flex-1">
                <p className="truncate text-sm font-semibold text-white">{s.title}</p>
                <p className="truncate text-xs text-zinc-400">
                  {s.genreName} • {s.albumName} • {formatDuration(s.duration)} • {formatNumber(s.listenCount)} lượt nghe
                </p>
              </div>
              {s.isExclusive && (
                <span className="rounded-full bg-amber-500/20 px-2.5 py-0.5 text-[10px] font-bold text-amber-300">
                  Độc quyền
                </span>
              )}
              <button
                onClick={() => openEdit(s)}
                className="rounded-lg border border-white/10 p-2 text-zinc-300 hover:border-amber-400/50 hover:text-amber-300"
                title="Chỉnh sửa bài hát & lời"
              >
                <Edit3 className="h-4 w-4" />
              </button>
              <button
                onClick={() => handleDeleteSong(s)}
                className="rounded-lg border border-rose-500/25 p-2 text-rose-300 hover:bg-rose-500/20"
                title="Xóa bài hát"
              >
                <Trash2 className="h-4 w-4" />
              </button>
            </div>
          ))}
        </div>
      </div>

      {/* Edit Modal */}
      {editing && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/70 p-4 backdrop-blur-sm">
          <form onSubmit={handleSaveEdit} className="glass w-full max-w-lg space-y-4 rounded-2xl p-6 shadow-2xl">
            <h3 className="text-lg font-bold text-white">Chỉnh sửa: {editing.title}</h3>
            <input
              required
              value={editTitle}
              onChange={(e) => setEditTitle(e.target.value)}
              className="w-full rounded-xl border border-white/10 bg-white/[0.06] px-3.5 py-2 text-sm text-white outline-none"
            />
            <div className="grid grid-cols-2 gap-3">
              <select
                value={editGenreId}
                onChange={(e) => setEditGenreId(Number(e.target.value))}
                className="rounded-xl border border-white/10 bg-zinc-900 px-3 py-2 text-sm text-white"
              >
                {genres.map((g) => (
                  <option key={g.id} value={g.id}>{g.name}</option>
                ))}
              </select>
              <select
                value={editAlbumId}
                onChange={(e) => setEditAlbumId(Number(e.target.value))}
                className="rounded-xl border border-white/10 bg-zinc-900 px-3 py-2 text-sm text-white"
              >
                <option value={0}>Đĩa đơn (Single)</option>
                {profile.albums.map((a) => (
                  <option key={a.id} value={a.id}>{a.title}</option>
                ))}
              </select>
            </div>
            <label className="flex items-center gap-2 text-xs text-amber-200">
              <input
                type="checkbox"
                checked={editExclusive}
                onChange={(e) => setEditExclusive(e.target.checked)}
                className="h-4 w-4 accent-amber-500"
              />
              Độc quyền Audiophile
            </label>
            <textarea
              rows={6}
              value={editLyrics}
              onChange={(e) => setEditLyrics(e.target.value)}
              placeholder="Lời bài hát (.lrc hoặc văn bản thường)"
              className="w-full rounded-xl border border-white/10 bg-white/[0.05] p-3 text-xs text-white outline-none"
            />
            <div className="flex justify-end gap-2">
              <button
                type="button"
                onClick={() => setEditing(null)}
                className="rounded-xl border border-white/10 px-4 py-2 text-xs text-zinc-300"
              >
                Hủy
              </button>
              <button className="rounded-xl bg-amber-500 px-5 py-2 text-xs font-bold text-zinc-950">
                Lưu thay đổi
              </button>
            </div>
          </form>
        </div>
      )}
    </div>
  );
};
