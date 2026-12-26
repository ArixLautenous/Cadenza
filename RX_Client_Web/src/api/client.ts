import {
  AlbumDto,
  ApiMessageResponse,
  GenreDto,
  LoginResponse,
  PlaylistDetailDto,
  PlaylistDto,
  SongDto,
  SubscriptionPlanDto,
  UserProfileDto,
  UserRole,
} from '../types';

export interface HealthResponse {
  status: string;
  service: string;
  database: string;
  isFallback?: boolean;
  fallbackReason?: string;
  songs: number;
  supabaseUrlConfigured?: boolean;
  supabaseStorageConfigured?: boolean;
  supabaseStorageOnline?: boolean;
  realtimeTables?: string[];
  timestamp?: string;
}

export function toLocalFallbackAssetUrl(url?: string | null): string | null {
  if (!url) return null;
  const marker = '/storage/v1/object/public/';
  const idx = url.toLowerCase().indexOf(marker);
  if (idx < 0) return null;

  let tail = url.slice(idx + marker.length);
  const qIdx = tail.indexOf('?');
  if (qIdx >= 0) tail = tail.slice(0, qIdx);

  const slashIdx = tail.indexOf('/');
  if (slashIdx <= 0 || slashIdx >= tail.length - 1) return null;

  const bucket = tail.slice(0, slashIdx).toLowerCase();
  const objectPath = tail.slice(slashIdx + 1).replace(/^\/+/, '');
  const base = activeBaseUrl || '';

  if (objectPath.toLowerCase().startsWith('covers/')) {
    return `${base}/Images/covers/${objectPath.slice('covers/'.length)}`;
  }
  if (objectPath.toLowerCase().startsWith('avatars/')) {
    return `${base}/Images/avatars/${objectPath.slice('avatars/'.length)}`;
  }
  if (bucket.includes('stems')) {
    return `${base}/Audio/separated/${objectPath}`;
  }
  return null;
}

const ENV_BASE_URL =
  (import.meta.env.VITE_API_BASE_URL as string | undefined)?.trim().replace(/\/+$/, '') ?? '';

let activeBaseUrl = ENV_BASE_URL;

export function getApiBaseUrl(): string {
  return activeBaseUrl;
}

const FALLBACK_CANDIDATES = [
  'http://localhost:5158',
  'http://127.0.0.1:5158',
  'https://localhost:7210',
];

const TOKEN_KEY = 'cadenza_jwt_token';

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_KEY);
}

export function setStoredToken(token: string | null) {
  if (token) localStorage.setItem(TOKEN_KEY, token);
  else localStorage.removeItem(TOKEN_KEY);
}

async function probeHealthAt(base: string): Promise<HealthResponse | null> {
  try {
    const controller = new AbortController();
    const timer = window.setTimeout(() => controller.abort(), 2500);
    const res = await fetch(`${base}/api/health`, {
      method: 'GET',
      signal: controller.signal,
    });
    window.clearTimeout(timer);
    if (!res.ok) return null;
    const data = (await res.json()) as HealthResponse;
    if (data?.status === 'ok') return data;
    return null;
  } catch {
    return null;
  }
}

export async function checkHealth(): Promise<{ ok: boolean; baseUrl: string; data?: HealthResponse }> {
  const tried = new Set<string>();
  const candidates = [activeBaseUrl, ...FALLBACK_CANDIDATES];

  for (const base of candidates) {
    if (tried.has(base)) continue;
    tried.add(base);
    const data = await probeHealthAt(base);
    if (data) {
      activeBaseUrl = base;
      return { ok: true, baseUrl: base || window.location.origin, data };
    }
  }

  return { ok: false, baseUrl: activeBaseUrl || 'http://localhost:5158' };
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const token = getStoredToken();
  const headers = new Headers(options.headers);
  if (token) headers.set('Authorization', `Bearer ${token}`);
  if (!(options.body instanceof FormData) && options.body && !headers.has('Content-Type')) {
    headers.set('Content-Type', 'application/json');
  }

  let res: Response;
  try {
    res = await fetch(`${activeBaseUrl}${path}`, {
      ...options,
      headers,
    });
  } catch {
    // Try auto-discovery once before failing
    const health = await checkHealth();
    if (health.ok) {
      try {
        res = await fetch(`${activeBaseUrl}${path}`, {
          ...options,
          headers,
        });
      } catch {
        throw new Error(
          `Không kết nối được tới RX Server (${activeBaseUrl || 'http://localhost:5158'}). Hãy kiểm tra Backend đã bật chưa.`
        );
      }
    } else {
      throw new Error(
        'Không kết nối được tới RX Server (http://localhost:5158). Hãy kiểm tra Backend đã bật chưa.'
      );
    }
  }

  if (!res.ok) {
    let msg = `Lỗi HTTP ${res.status}`;
    try {
      const text = await res.text();
      if (text) {
        try {
          const parsed = JSON.parse(text);
          msg = parsed.message || parsed.Message || parsed.title || text;
        } catch {
          msg = text;
        }
      }
    } catch {
      // ignore
    }
    throw new Error(msg);
  }

  if (res.status === 204) return undefined as T;
  const contentType = res.headers.get('content-type') || '';
  if (contentType.includes('application/json')) {
    return res.json() as Promise<T>;
  }
  return (await res.text()) as unknown as T;
}

export function buildStreamUrl(songId: number): string {
  const token = getStoredToken() || '';
  return `${activeBaseUrl}/api/songs/${songId}/stream?access_token=${encodeURIComponent(token)}`;
}

export const api = {
  checkHealth,

  // Auth
  login: (username: string, password: string) =>
    request<LoginResponse>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ username, password }),
    }),
  register: (payload: {
    username: string;
    password: string;
    confirmPassword: string;
    email: string;
    role: UserRole;
  }) =>
    request<ApiMessageResponse>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),
  forgotPassword: (email: string) =>
    request<ApiMessageResponse>('/api/auth/forgot-password', {
      method: 'POST',
      body: JSON.stringify({ email }),
    }),
  resetPassword: (payload: { email: string; code: string; newPassword: string }) =>
    request<ApiMessageResponse>('/api/auth/reset-password', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  // Catalog & Songs
  getSongs: (params?: { genreId?: number; albumId?: number; exclusiveOnly?: boolean; hasStems?: boolean }) => {
    const qs = new URLSearchParams();
    if (params?.genreId) qs.set('genreId', String(params.genreId));
    if (params?.albumId) qs.set('albumId', String(params.albumId));
    if (params?.exclusiveOnly) qs.set('exclusiveOnly', 'true');
    if (params?.hasStems) qs.set('hasStems', 'true');
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return request<SongDto[]>(`/api/songs${suffix}`);
  },
  getSong: (id: number) => request<SongDto>(`/api/songs/${id}`),
  searchSongs: (query: string) => request<SongDto[]>(`/api/songs/search?query=${encodeURIComponent(query)}`),
  getGenres: () => request<GenreDto[]>('/api/genres'),
  getAlbums: () => request<AlbumDto[]>('/api/albums'),
  getSubscriptions: () => request<SubscriptionPlanDto[]>('/api/subscriptions'),

  // Playlists
  getPlaylists: () => request<PlaylistDto[]>('/api/playlists'),
  getPlaylist: (id: number) => request<PlaylistDetailDto>(`/api/playlists/${id}`),
  createPlaylist: (name: string, isPublic = true) =>
    request<PlaylistDto>('/api/playlists', {
      method: 'POST',
      body: JSON.stringify({ name, isPublic }),
    }),
  updatePlaylist: (id: number, name: string, isPublic: boolean) =>
    request<ApiMessageResponse>(`/api/playlists/${id}`, {
      method: 'PUT',
      body: JSON.stringify({ name, isPublic }),
    }),
  deletePlaylist: (id: number) =>
    request<ApiMessageResponse>(`/api/playlists/${id}`, { method: 'DELETE' }),
  addSongToPlaylist: (playlistId: number, songId: number) =>
    request<ApiMessageResponse>(`/api/playlists/${playlistId}/songs`, {
      method: 'POST',
      body: JSON.stringify({ songId }),
    }),
  removeSongFromPlaylist: (playlistId: number, songId: number) =>
    request<ApiMessageResponse>(`/api/playlists/${playlistId}/songs/${songId}`, {
      method: 'DELETE',
    }),

  // User Profile & Settings
  getProfile: () => request<UserProfileDto>('/api/users/profile'),
  uploadAvatar: (file: File) => {
    const fd = new FormData();
    fd.append('image', file);
    return request<ApiMessageResponse>('/api/users/avatar', { method: 'POST', body: fd });
  },
  updateBio: (bio: string) =>
    request<ApiMessageResponse>('/api/users/bio', {
      method: 'PUT',
      body: JSON.stringify({ bio }),
    }),
  changePassword: (oldPassword: string, newPassword: string) =>
    request<ApiMessageResponse>('/api/users/change-password', {
      method: 'PUT',
      body: JSON.stringify({ oldPassword, newPassword }),
    }),
  changeUsername: (newUsername: string) =>
    request<ApiMessageResponse>('/api/users/change-username', {
      method: 'PUT',
      body: JSON.stringify({ newUsername }),
    }),
  updateEmail: (email: string) =>
    request<ApiMessageResponse>('/api/users/update-email', {
      method: 'PUT',
      body: JSON.stringify({ email }),
    }),
  upgradePlan: (planId: number, paymentMethod: string) =>
    request<ApiMessageResponse>('/api/payment/upgrade', {
      method: 'POST',
      body: JSON.stringify({ planId, paymentMethod }),
    }),

  // Artist Studio
  uploadSong: (form: FormData) =>
    request<{ message: string; songId: number }>('/api/artist/upload', {
      method: 'POST',
      body: form,
    }),
  syncStorage: () =>
    request<{ message?: string; Message?: string; syncedCount?: number; SyncedCount?: number }>(
      '/api/artist/sync-storage',
      { method: 'POST' }
    ),
  createAlbum: (title: string, coverImage?: File | null) => {
    const fd = new FormData();
    fd.append('Title', title);
    if (coverImage) fd.append('CoverImage', coverImage);
    return request<{ message: string; albumId: number }>('/api/artist/album', {
      method: 'POST',
      body: fd,
    });
  },
  updateSong: (
    id: number,
    payload: { title: string; genreId: number; albumId?: number | null; isExclusive: boolean; lyrics?: string }
  ) =>
    request<ApiMessageResponse>(`/api/artist/songs/${id}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    }),
  deleteSong: (id: number) =>
    request<ApiMessageResponse>(`/api/artist/songs/${id}`, { method: 'DELETE' }),
};
