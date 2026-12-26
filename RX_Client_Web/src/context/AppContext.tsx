import React, { createContext, useCallback, useContext, useEffect, useRef, useState } from 'react';
import { api, buildStreamUrl, getStoredToken, setStoredToken, toLocalFallbackAssetUrl } from '../api/client';
import { audioEngine, RepeatMode } from '../audio/WebAudioEngine';
import { supabase } from '../lib/supabase';
import {
  AlbumDto,
  AppPage,
  GenreDto,
  PlaylistDto,
  SongDto,
  SubscriptionPlanDto,
  UserProfileDto,
} from '../types';

export interface LiveListener {
  key: string;
  username: string;
  songTitle: string | null;
  artistName: string | null;
  isPlaying: boolean;
}

export type RealtimeStatus = 'disabled' | 'connecting' | 'connected' | 'error';

interface ToastMessage {
  id: number;
  text: string;
  type: 'info' | 'success' | 'error';
}

interface AppContextValue {
  // Auth & Profile
  token: string | null;
  profile: UserProfileDto | null;
  loadingAuth: boolean;
  loginSuccess: (token: string) => Promise<void>;
  logout: () => void;
  refreshProfile: () => Promise<void>;

  // Navigation
  page: AppPage;
  setPage: (p: AppPage) => void;
  toggleNowPlaying: () => void;
  selectedPlaylistId: number | null;
  openPlaylist: (id: number) => void;
  searchQuery: string;
  setSearchQuery: (q: string) => void;

  // Appearance
  ambientGlowEnabled: boolean;
  toggleAmbientGlow: () => void;

  // Supabase Realtime
  realtimeStatus: RealtimeStatus;
  liveListeners: LiveListener[];

  // Catalog Data
  songs: SongDto[];
  genres: GenreDto[];
  albums: AlbumDto[];
  playlists: PlaylistDto[];
  plans: SubscriptionPlanDto[];
  refreshCatalog: () => Promise<void>;
  refreshPlaylists: () => Promise<void>;

  // Player & Queue
  queue: SongDto[];
  currentIndex: number;
  currentSong: SongDto | null;
  isPlaying: boolean;
  currentTime: number;
  duration: number;
  volume: number;
  shuffle: boolean;
  repeatMode: RepeatMode;
  vocalMix: number; // 0..1
  stemMode: boolean;
  eqGains: number[];
  playSong: (song: SongDto, newQueue?: SongDto[]) => Promise<void>;
  togglePlay: () => Promise<void>;
  nextTrack: () => Promise<void>;
  prevTrack: () => Promise<void>;
  seek: (seconds: number) => void;
  setVolume: (vol: number) => void;
  toggleShuffle: () => void;
  cycleRepeat: () => void;
  setVocalMix: (val: number) => Promise<void>;
  setEqBand: (index: number, gainDb: number) => void;
  applyEqPreset: (name: string) => void;
  removeFromQueue: (index: number) => void;

  // Toasts
  toasts: ToastMessage[];
  notify: (text: string, type?: 'info' | 'success' | 'error') => void;
}

const AppContext = createContext<AppContextValue | null>(null);

export const AppProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [token, setToken] = useState<string | null>(() => getStoredToken());
  const [profile, setProfile] = useState<UserProfileDto | null>(null);
  const [loadingAuth, setLoadingAuth] = useState(true);

  const [page, setPageState] = useState<AppPage>('home');
  const previousPageRef = React.useRef<AppPage>('home');
  const [selectedPlaylistId, setSelectedPlaylistId] = useState<number | null>(null);
  const [searchQuery, setSearchQuery] = useState('');
  const [ambientGlowEnabled, setAmbientGlowEnabled] = useState<boolean>(() => {
    try {
      return localStorage.getItem('cadenza_ambient_glow') !== 'false';
    } catch {
      return true;
    }
  });

  const setPage = useCallback((next: AppPage) => {
    setPageState((curr) => {
      if (next === 'now-playing' && curr !== 'now-playing') {
        previousPageRef.current = curr;
      } else if (next !== 'now-playing') {
        previousPageRef.current = next;
      }
      return next;
    });
  }, []);

  const toggleNowPlaying = useCallback(() => {
    setPageState((curr) => {
      if (curr === 'now-playing') {
        return previousPageRef.current || 'home';
      }
      previousPageRef.current = curr;
      return 'now-playing';
    });
  }, []);

  const toggleAmbientGlow = useCallback(() => {
    setAmbientGlowEnabled((prev) => {
      const next = !prev;
      try {
        localStorage.setItem('cadenza_ambient_glow', String(next));
      } catch {
        // ignore
      }
      return next;
    });
  }, []);

  const [songs, setSongs] = useState<SongDto[]>([]);
  const [genres, setGenres] = useState<GenreDto[]>([]);
  const [albums, setAlbums] = useState<AlbumDto[]>([]);
  const [playlists, setPlaylists] = useState<PlaylistDto[]>([]);
  const [plans, setPlans] = useState<SubscriptionPlanDto[]>([]);

  const [queue, setQueue] = useState<SongDto[]>([]);
  const [currentIndex, setCurrentIndex] = useState(-1);
  const [shuffle, setShuffle] = useState(false);
  const [repeatMode, setRepeatMode] = useState<RepeatMode>('off');
  const [vocalMix, setVocalMixState] = useState(1);
  const [tick, setTick] = useState(0);

  const [toasts, setToasts] = useState<ToastMessage[]>([]);
  const [realtimeStatus, setRealtimeStatus] = useState<RealtimeStatus>(() =>
    supabase ? 'connecting' : 'disabled'
  );
  const [liveListeners, setLiveListeners] = useState<LiveListener[]>([]);
  const presenceChannelRef = useRef<ReturnType<NonNullable<typeof supabase>['channel']> | null>(null);
  const presenceSubscribedRef = useRef(false);
  const presenceKeyRef = useRef(`cadenza-${Math.random().toString(36).slice(2, 10)}`);

  const notify = useCallback((text: string, type: 'info' | 'success' | 'error' = 'info') => {
    const id = Date.now() + Math.floor(Math.random() * 1000);
    setToasts((prev) => [...prev, { id, text, type }]);
    window.setTimeout(() => {
      setToasts((prev) => prev.filter((t) => t.id !== id));
    }, 3600);
  }, []);

  useEffect(() => {
    const unsub = audioEngine.subscribe(() => setTick((t) => t + 1));
    return () => {
      unsub();
    };
  }, []);

  const refreshCatalog = useCallback(async () => {
    try {
      const [s, g, a, p] = await Promise.all([
        api.getSongs(),
        api.getGenres(),
        api.getAlbums(),
        api.getSubscriptions(),
      ]);
      setSongs(s);
      setGenres(g);
      setAlbums(a);
      setPlans(p);
    } catch (err) {
      console.error(err);
    }
  }, []);

  const refreshPlaylists = useCallback(async () => {
    if (!getStoredToken()) return;
    try {
      const pl = await api.getPlaylists();
      setPlaylists(pl);
    } catch {
      // ignore
    }
  }, []);

  const refreshProfile = useCallback(async () => {
    if (!getStoredToken()) return;
    const prof = await api.getProfile();
    setProfile(prof);
    await refreshCatalog();
  }, [refreshCatalog]);

  const logout = useCallback(() => {
    audioEngine.stop();
    setStoredToken(null);
    setToken(null);
    setProfile(null);
    setPlaylists([]);
    setQueue([]);
    setCurrentIndex(-1);
    setPage('home');
  }, []);

  const loginSuccess = useCallback(
    async (newToken: string) => {
      setStoredToken(newToken);
      setToken(newToken);
      const prof = await api.getProfile();
      setProfile(prof);
      await Promise.all([refreshCatalog(), refreshPlaylists()]);
      setPage('home');
    },
    [refreshCatalog, refreshPlaylists]
  );

  // Initial session restore
  useEffect(() => {
    let active = true;
    const boot = async () => {
      const existing = getStoredToken();
      if (!existing) {
        setLoadingAuth(false);
        return;
      }
      try {
        const prof = await api.getProfile();
        if (!active) return;
        setProfile(prof);
        await Promise.all([refreshCatalog(), refreshPlaylists()]);
      } catch {
        if (!active) return;
        setStoredToken(null);
        setToken(null);
      } finally {
        if (active) setLoadingAuth(false);
      }
    };
    void boot();
    return () => {
      active = false;
    };
  }, [refreshCatalog, refreshPlaylists]);

  const currentSong = currentIndex >= 0 && currentIndex < queue.length ? queue[currentIndex] : null;

  const playSong = useCallback(
    async (song: SongDto, newQueue?: SongDto[]) => {
      if (song.isLocked) {
        notify('Bài hát độc quyền — Hãy nâng cấp gói Audiophile để nghe bản Lossless này!', 'error');
        setPage('profile');
        return;
      }

      const nextQ = newQueue && newQueue.length > 0 ? newQueue : queue.length > 0 ? queue : songs;
      let idx = nextQ.findIndex((s) => s.id === song.id);
      let finalQ = nextQ;
      if (idx === -1) {
        finalQ = [song, ...nextQ];
        idx = 0;
      }

      setQueue(finalQ);
      setCurrentIndex(idx);
      setVocalMixState(1);

      try {
        await audioEngine.playStandard(buildStreamUrl(song.id));
        // Refresh full song metadata quietly (lyrics / stems / listen count)
        void api.getSong(song.id).then((fresh) => {
          setQueue((prev) => prev.map((item) => (item.id === fresh.id ? fresh : item)));
        }).catch(() => {});
      } catch (err) {
        notify(err instanceof Error ? err.message : 'Không thể phát bài hát này.', 'error');
      }
    },
    [notify, queue, songs]
  );

  const nextTrack = useCallback(async () => {
    if (queue.length === 0) return;
    if (repeatMode === 'one' && currentSong) {
      audioEngine.seek(0);
      await audioEngine.resume();
      return;
    }

    let nextIdx = currentIndex + 1;
    if (shuffle && queue.length > 1) {
      do {
        nextIdx = Math.floor(Math.random() * queue.length);
      } while (nextIdx === currentIndex);
    } else if (nextIdx >= queue.length) {
      if (repeatMode === 'all') nextIdx = 0;
      else {
        audioEngine.stop();
        return;
      }
    }

    const next = queue[nextIdx];
    if (next) {
      await playSong(next, queue);
    }
  }, [currentIndex, currentSong, playSong, queue, repeatMode, shuffle]);

  const prevTrack = useCallback(async () => {
    if (queue.length === 0) return;
    if (audioEngine.currentTime > 3) {
      audioEngine.seek(0);
      return;
    }
    const prevIdx = currentIndex > 0 ? currentIndex - 1 : queue.length - 1;
    await playSong(queue[prevIdx], queue);
  }, [currentIndex, playSong, queue]);

  useEffect(() => {
    audioEngine.onEnded = () => {
      void nextTrack();
    };
  }, [nextTrack]);

  const togglePlay = useCallback(async () => {
    if (!currentSong) {
      if (songs.length > 0) await playSong(songs[0], songs);
      return;
    }
    if (audioEngine.isPlaying) audioEngine.pause();
    else await audioEngine.resume();
  }, [currentSong, playSong, songs]);

  const setVocalMix = useCallback(
    async (val: number) => {
      const clamped = Math.min(1, Math.max(0, val));
      setVocalMixState(clamped);

      if (!currentSong || !currentSong.hasStems || !currentSong.instrumentalUrl || !currentSong.vocalUrl) {
        return;
      }

      if (audioEngine.mode === 'standard' && clamped < 0.99) {
        try {
          await audioEngine.switchToStems(currentSong.instrumentalUrl, currentSong.vocalUrl, clamped, 1);
          notify('Đã kích hoạt Live Karaoke Stem Mixer', 'success');
        } catch {
          notify('Không thể tải luồng Stem AI để trộn trực tiếp.', 'error');
        }
      } else if (audioEngine.mode === 'stems') {
        audioEngine.setStemLevels(clamped, 1);
      }
    },
    [currentSong, notify]
  );

  const openPlaylist = useCallback((id: number) => {
    setSelectedPlaylistId(id);
    setPage('playlist');
  }, []);

  const removeFromQueue = useCallback(
    (index: number) => {
      setQueue((prev) => {
        const next = prev.filter((_, idx) => idx !== index);
        if (index < currentIndex) setCurrentIndex((i) => i - 1);
        else if (index === currentIndex && next.length === 0) setCurrentIndex(-1);
        return next;
      });
    },
    [currentIndex]
  );

  // Derived tick-reactive values
  void tick;

  // Global image fallback: if Supabase Storage CDN fails, fall back automatically to local RX Server assets
  useEffect(() => {
    const handleImgError = (event: Event) => {
      const target = event.target;
      if (!(target instanceof HTMLImageElement)) return;
      if (target.dataset.localFallbackTried === '1') return;
      const fallback = toLocalFallbackAssetUrl(target.currentSrc || target.src);
      if (fallback && fallback !== target.src) {
        target.dataset.localFallbackTried = '1';
        target.src = fallback;
      }
    };
    window.addEventListener('error', handleImgError, true);
    return () => window.removeEventListener('error', handleImgError, true);
  }, []);

  // Offline/online browser detection for graceful Realtime fallback
  useEffect(() => {
    const onOffline = () => {
      presenceSubscribedRef.current = false;
      setRealtimeStatus('error');
    };
    const onOnline = () => {
      void refreshCatalog();
      void refreshPlaylists();
      if (presenceSubscribedRef.current) setRealtimeStatus('connected');
    };
    window.addEventListener('offline', onOffline);
    window.addEventListener('online', onOnline);
    return () => {
      window.removeEventListener('offline', onOffline);
      window.removeEventListener('online', onOnline);
    };
  }, [refreshCatalog, refreshPlaylists]);

  // Fallback polling when Supabase Realtime WebSocket is unavailable/offline
  useEffect(() => {
    if (realtimeStatus !== 'error' && realtimeStatus !== 'disabled') return;
    const interval = window.setInterval(() => {
      if (document.visibilityState === 'visible') {
        void refreshCatalog();
        void refreshPlaylists();
      }
    }, 20000);
    return () => window.clearInterval(interval);
  }, [realtimeStatus, refreshCatalog, refreshPlaylists]);

  // Supabase Realtime: postgres_changes + Presence
  useEffect(() => {
    const client = supabase;
    if (!client) {
      setRealtimeStatus('disabled');
      setLiveListeners([]);
      return;
    }

    let catalogTimer: number | null = null;
    let playlistTimer: number | null = null;
    const scheduleCatalogRefresh = () => {
      if (catalogTimer) window.clearTimeout(catalogTimer);
      catalogTimer = window.setTimeout(() => {
        void refreshCatalog();
      }, 350);
    };
    const schedulePlaylistRefresh = () => {
      if (playlistTimer) window.clearTimeout(playlistTimer);
      playlistTimer = window.setTimeout(() => {
        void refreshPlaylists();
        window.dispatchEvent(new CustomEvent('cadenza:realtime-playlists'));
      }, 350);
    };

    const dbChannel = client
      .channel('cadenza-db-changes')
      .on(
        'postgres_changes',
        { event: '*', schema: 'public', table: 'Songs' },
        (payload) => {
          if (payload.eventType === 'UPDATE' && payload.new && typeof payload.new === 'object') {
            const row = payload.new as Record<string, unknown>;
            const songId = Number(row.Id);
            const listenCount = Number(row.ListenCount);
            if (!Number.isNaN(songId) && !Number.isNaN(listenCount)) {
              setSongs((prev) =>
                prev.map((s) => (s.id === songId ? { ...s, listenCount } : s))
              );
              setQueue((prev) =>
                prev.map((s) => (s.id === songId ? { ...s, listenCount } : s))
              );
            }
            const oldRow = (payload.old ?? {}) as Record<string, unknown>;
            if (
              row.Title !== oldRow.Title ||
              row.CoverImageUrl !== oldRow.CoverImageUrl ||
              row.VocalUrl !== oldRow.VocalUrl ||
              row.InstrumentUrl !== oldRow.InstrumentUrl
            ) {
              scheduleCatalogRefresh();
            }
            return;
          }
          scheduleCatalogRefresh();
        }
      )
      .on(
        'postgres_changes',
        { event: '*', schema: 'public', table: 'Albums' },
        () => scheduleCatalogRefresh()
      )
      .on(
        'postgres_changes',
        { event: '*', schema: 'public', table: 'Playlists' },
        () => schedulePlaylistRefresh()
      )
      .on(
        'postgres_changes',
        { event: '*', schema: 'public', table: 'PlaylistSongs' },
        () => schedulePlaylistRefresh()
      )
      .subscribe();

    setRealtimeStatus('connecting');
    const presenceChannel = client.channel('cadenza-live-room', {
      config: { presence: { key: presenceKeyRef.current } },
    });
    presenceChannelRef.current = presenceChannel;

    const syncPresenceList = () => {
      const state = presenceChannel.presenceState<{
        username?: string;
        songTitle?: string | null;
        artistName?: string | null;
        isPlaying?: boolean;
      }>();
      const entries: LiveListener[] = [];
      for (const [key, metas] of Object.entries(state)) {
        const latest = metas?.[metas.length - 1];
        if (!latest) continue;
        entries.push({
          key,
          username: latest.username || 'Thính giả',
          songTitle: latest.songTitle ?? null,
          artistName: latest.artistName ?? null,
          isPlaying: Boolean(latest.isPlaying),
        });
      }
      setLiveListeners(entries);
    };

    presenceChannel
      .on('presence', { event: 'sync' }, syncPresenceList)
      .subscribe((status) => {
        if (status === 'SUBSCRIBED') {
          presenceSubscribedRef.current = true;
          setRealtimeStatus('connected');
          void presenceChannel.track({
            username: profile?.username || 'Thính giả',
            songTitle: currentSong?.title || null,
            artistName: currentSong?.artistName || null,
            isPlaying: audioEngine.isPlaying,
          });
        } else if (status === 'CHANNEL_ERROR' || status === 'TIMED_OUT') {
          presenceSubscribedRef.current = false;
          setRealtimeStatus('error');
        }
      });

    return () => {
      presenceSubscribedRef.current = false;
      presenceChannelRef.current = null;
      if (catalogTimer) window.clearTimeout(catalogTimer);
      if (playlistTimer) window.clearTimeout(playlistTimer);
      void client.removeChannel(dbChannel);
      void client.removeChannel(presenceChannel);
    };
    // Subscribe once per mount; track updates are pushed in the effect below.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    const channel = presenceChannelRef.current;
    if (!channel || !presenceSubscribedRef.current) return;
    void channel.track({
      username: profile?.username || 'Thính giả',
      songTitle: currentSong?.title || null,
      artistName: currentSong?.artistName || null,
      isPlaying: audioEngine.isPlaying,
    });
  }, [profile?.username, currentSong?.id, currentSong?.title, currentSong?.artistName, audioEngine.isPlaying]);

  const value: AppContextValue = {
    token,
    profile,
    loadingAuth,
    loginSuccess,
    logout,
    refreshProfile,

    page,
    setPage,
    toggleNowPlaying,
    selectedPlaylistId,
    openPlaylist,
    searchQuery,
    setSearchQuery,

    ambientGlowEnabled,
    toggleAmbientGlow,

    realtimeStatus,
    liveListeners,

    songs,
    genres,
    albums,
    playlists,
    plans,
    refreshCatalog,
    refreshPlaylists,

    queue,
    currentIndex,
    currentSong,
    isPlaying: audioEngine.isPlaying,
    currentTime: audioEngine.currentTime,
    duration: audioEngine.duration || currentSong?.duration || 0,
    volume: audioEngine.volume,
    shuffle,
    repeatMode,
    vocalMix,
    stemMode: audioEngine.mode === 'stems',
    eqGains: [...audioEngine.eqGains],
    playSong,
    togglePlay,
    nextTrack,
    prevTrack,
    seek: (s) => audioEngine.seek(s),
    setVolume: (v) => audioEngine.setVolume(v),
    toggleShuffle: () => setShuffle((s) => !s),
    cycleRepeat: () =>
      setRepeatMode((m) => (m === 'off' ? 'all' : m === 'all' ? 'one' : 'off')),
    setVocalMix,
    setEqBand: (i, g) => audioEngine.setEqBand(i, g),
    applyEqPreset: (name) => audioEngine.applyEqPreset(name),
    removeFromQueue,

    toasts,
    notify,
  };

  return <AppContext.Provider value={value}>{children}</AppContext.Provider>;
};

export function useApp() {
  const ctx = useContext(AppContext);
  if (!ctx) throw new Error('useApp must be used within AppProvider');
  return ctx;
}
