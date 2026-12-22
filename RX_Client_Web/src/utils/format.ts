import { UserRole } from '../types';

export function formatDuration(seconds: number): string {
  if (!Number.isFinite(seconds) || seconds < 0) return '0:00';
  const total = Math.floor(seconds);
  const mins = Math.floor(total / 60);
  const secs = total % 60;
  return `${mins}:${secs.toString().padStart(2, '0')}`;
}

export function formatNumber(num: number): string {
  if (num >= 1_000_000) return `${(num / 1_000_000).toFixed(1).replace(/\.0$/, '')}M`;
  if (num >= 1_000) return `${(num / 1_000).toFixed(1).replace(/\.0$/, '')}K`;
  return String(num);
}

export function formatVnd(amount: number): string {
  if (amount <= 0) return 'Miễn phí';
  return `${amount.toLocaleString('vi-VN')}đ/tháng`;
}

export function roleLabel(role: UserRole): string {
  switch (role) {
    case UserRole.Producer:
      return 'Producer';
    case UserRole.Composer:
      return 'Nhạc sĩ';
    case UserRole.Singer:
      return 'Ca sĩ';
    case UserRole.Admin:
      return 'Quản trị viên';
    default:
      return 'Người nghe';
  }
}

export function qualityBadgeText(planId: number): { label: string; sub: string; colorClass: string } {
  if (planId >= 3) {
    return {
      label: 'LOSSLESS',
      sub: '1411 kbps',
      colorClass: 'bg-amber-500/20 text-amber-300 border-amber-400/40',
    };
  }
  if (planId === 2) {
    return {
      label: 'PRO AAC',
      sub: '256 kbps',
      colorClass: 'bg-emerald-500/20 text-emerald-300 border-emerald-400/40',
    };
  }
  return {
    label: 'STANDARD',
    sub: '128 kbps',
    colorClass: 'bg-zinc-700/40 text-zinc-300 border-zinc-500/30',
  };
}
