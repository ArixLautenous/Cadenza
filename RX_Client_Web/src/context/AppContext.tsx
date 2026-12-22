import React, { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { api, buildStreamUrl, getStoredToken, setStoredToken } from '../api/client';
import { audioEngine, RepeatMode } from '../audio/WebAudioEngine';
import {
  AlbumDto,
  AppPage,
  GenreDto,
  PlaylistDto,
  SongDto,
  SubscriptionPlanDto,
  UserProfileDto,
} from '../types';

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
