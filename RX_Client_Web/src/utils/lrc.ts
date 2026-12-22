export interface LyricLine {
  time: number | null; // seconds if synced .lrc
  text: string;
}

const LRC_LINE_REGEX = /^\[(\d{1,2}):(\d{2})(?:\.(\d{1,3}))?\]\s*(.*)$/;

export function parseLyrics(raw?: string | null): { synced: boolean; lines: LyricLine[] } {
  if (!raw || !raw.trim()) {
    return { synced: false, lines: [] };
  }

  const rawLines = raw.split(/\r?\n/);
  const parsed: LyricLine[] = [];
  let hasTimestamp = false;

  for (const line of rawLines) {
    const trimmed = line.trim();
    if (!trimmed) {
      parsed.push({ time: null, text: '' });
      continue;
    }
    const match = trimmed.match(LRC_LINE_REGEX);
    if (match) {
      hasTimestamp = true;
      const mins = parseInt(match[1], 10);
      const secs = parseInt(match[2], 10);
      const msRaw = match[3] ? match[3].padEnd(3, '0').slice(0, 3) : '0';
      const time = mins * 60 + secs + parseInt(msRaw, 10) / 1000;
      parsed.push({ time, text: match[4] || '' });
    } else {
      parsed.push({ time: null, text: trimmed });
    }
  }

  return { synced: hasTimestamp, lines: parsed };
}

export function findActiveLyricIndex(lines: LyricLine[], currentTime: number): number {
  let active = -1;
  for (let i = 0; i < lines.length; i++) {
    const t = lines[i].time;
    if (t !== null && t <= currentTime + 0.15) {
      active = i;
    }
  }
  return active;
}
