import { createClient, type SupabaseClient } from '@supabase/supabase-js';

const SUPABASE_URL = (import.meta.env.VITE_SUPABASE_URL as string | undefined)?.trim() ?? '';
const SUPABASE_PUBLISHABLE_KEY =
  (import.meta.env.VITE_SUPABASE_PUBLISHABLE_KEY as string | undefined)?.trim() ?? '';

export const isSupabaseClientConfigured = Boolean(SUPABASE_URL && SUPABASE_PUBLISHABLE_KEY);
export const supabaseProjectUrl = SUPABASE_URL;

export const supabase: SupabaseClient | null = isSupabaseClientConfigured
  ? createClient(SUPABASE_URL, SUPABASE_PUBLISHABLE_KEY, {
      auth: {
        persistSession: false,
        autoRefreshToken: false,
      },
      realtime: {
        params: {
          eventsPerSecond: 10,
        },
      },
    })
  : null;

export interface SupabaseTableCheck<T> {
  table: string;
  ok: boolean;
  missingTable?: boolean;
  rows: T[];
  error?: string;
}

export interface TodoRow {
  id: number;
  title: string;
  created_at: string;
}

export interface PublicSongRow {
  Id: number;
  Title: string;
  ArtistName: string;
  ListenCount: number;
}

export interface SupabaseDataApiReport {
  configured: boolean;
  checkedAt: string;
  todos: SupabaseTableCheck<TodoRow>;
  songs: SupabaseTableCheck<PublicSongRow>;
}

function isMissingTableError(code?: string, message?: string): boolean {
  if (code === '42P01' || code === 'PGRST205') return true;
  if (!message) return false;
  return (
    message.includes('does not exist') ||
    message.includes('Could not find the table') ||
    message.includes('schema cache')
  );
}

export async function verifySupabaseDataApi(): Promise<SupabaseDataApiReport> {
  const checkedAt = new Date().toLocaleTimeString('vi-VN');
  if (!supabase) {
    return {
      configured: false,
      checkedAt,
      todos: { table: 'public.todos', ok: false, rows: [], error: 'Chưa cấu hình VITE_SUPABASE_URL / VITE_SUPABASE_PUBLISHABLE_KEY.' },
      songs: { table: 'public."Songs"', ok: false, rows: [], error: 'Chưa cấu hình VITE_SUPABASE_URL / VITE_SUPABASE_PUBLISHABLE_KEY.' },
    };
  }

  const [todosRes, songsRes] = await Promise.all([
    supabase.from('todos').select('id, title, created_at').order('id', { ascending: true }).limit(5),
    supabase.from('Songs').select('Id, Title, ArtistName, ListenCount').order('ListenCount', { ascending: false }).limit(3),
  ]);

  const todos: SupabaseTableCheck<TodoRow> = todosRes.error
    ? {
        table: 'public.todos',
        ok: false,
        missingTable: isMissingTableError(todosRes.error.code, todosRes.error.message),
        rows: [],
        error: todosRes.error.message,
      }
    : {
        table: 'public.todos',
        ok: true,
        rows: (todosRes.data ?? []) as TodoRow[],
      };

  const songs: SupabaseTableCheck<PublicSongRow> = songsRes.error
    ? {
        table: 'public."Songs"',
        ok: false,
        missingTable: isMissingTableError(songsRes.error.code, songsRes.error.message),
        rows: [],
        error: songsRes.error.message,
      }
    : {
        table: 'public."Songs"',
        ok: true,
        rows: (songsRes.data ?? []) as PublicSongRow[],
      };

  return {
    configured: true,
    checkedAt,
    todos,
    songs,
  };
}
