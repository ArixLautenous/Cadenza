import React, { useEffect, useState } from 'react';
import { Search as SearchIcon } from 'lucide-react';
import { api } from '../api/client';
import { SongRow } from '../components/SongRow';
import { useApp } from '../context/AppContext';
import { SongDto } from '../types';

export const SearchPage: React.FC = () => {
  const { searchQuery, setSearchQuery, songs } = useApp();
  const [results, setResults] = useState<SongDto[]>([]);
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    const q = searchQuery.trim();
    if (!q) {
      setResults(songs);
      return;
    }

    let cancelled = false;
    setLoading(true);
    const timer = window.setTimeout(async () => {
      try {
        const res = await api.searchSongs(q);
        if (!cancelled) setResults(res);
      } catch {
        if (!cancelled) setResults([]);
      } finally {
        if (!cancelled) setLoading(false);
      }
    }, 220);

    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [searchQuery, songs]);

  return (
    <div className="space-y-6 pb-12">
      <div className="flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
        <div>
          <h2 className="font-[var(--font-display)] text-3xl font-bold text-white">Tìm kiếm</h2>
          <p className="mt-1 text-sm text-zinc-400">
            {searchQuery.trim()
              ? `Kết quả cho "${searchQuery.trim()}" (${results.length})`
              : 'Nhập tên bài hát, nghệ sĩ, album hoặc thể loại để khám phá'}
          </p>
        </div>
        {searchQuery && (
          <button
            onClick={() => setSearchQuery('')}
            className="text-xs font-medium text-amber-400 hover:underline"
          >
            Xóa bộ lọc
          </button>
        )}
      </div>

      <div className="glass rounded-2xl p-2">
        {loading ? (
          <p className="py-12 text-center text-sm text-zinc-400">Đang tìm kiếm...</p>
        ) : results.length > 0 ? (
          results.map((song, i) => (
            <SongRow key={song.id} song={song} index={i} queueContext={results} />
          ))
        ) : (
          <div className="flex flex-col items-center justify-center py-14 text-zinc-500">
            <SearchIcon className="mb-3 h-10 w-10 opacity-40" />
            <p className="text-sm">Không tìm thấy bài hát phù hợp.</p>
          </div>
        )}
      </div>
    </div>
  );
};
