import { toLocalFallbackAssetUrl } from '../api/client';

export const EQ_BANDS = [31, 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000] as const;

export const EQ_LABELS = ['31Hz', '62Hz', '125Hz', '250Hz', '500Hz', '1K', '2K', '4K', '8K', '16K'] as const;

export const EQ_PRESETS: Record<string, number[]> = {
  'Mặc định': [0, 0, 0, 0, 0, 0, 0, 0, 0, 0],
  'Bass Boost': [7, 6, 5, 2, 0, -1, 0, 1, 2, 2],
  'Giọng hát': [-3, -2, -1, 2, 5, 5, 4, 2, 0, -1],
  Audiophile: [3, 2, 0, -1, 0, 1, 2, 3, 4, 3],
  Rock: [5, 4, 2, -1, -2, 0, 2, 4, 5, 5],
  Pop: [-1, 2, 4, 4, 2, 0, -1, 1, 2, 3],
};

export type RepeatMode = 'off' | 'all' | 'one';

/**
 * Singleton Web Audio engine supporting:
 * - Standard single-stream playback (/api/songs/{id}/stream)
 * - Live Karaoke Stem Mix Mode (synchronized beat + vocal HTMLAudioElements)
 * - Shared 10-band BiquadFilterNode Equalizer graph
 * Note: createMediaElementSource is called ONCE per HTMLAudioElement.
 */
class WebAudioEngine {
  private ctx: AudioContext | null = null;
  private filters: BiquadFilterNode[] = [];
  private masterGain: GainNode | null = null;
  private mainEl: HTMLAudioElement;
  private beatEl: HTMLAudioElement;
  private vocalEl: HTMLAudioElement;
  private mainGain: GainNode | null = null;
  private beatGain: GainNode | null = null;
  private vocalGain: GainNode | null = null;
  private graphReady = false;

  public mode: 'standard' | 'stems' = 'standard';
  public vocalLevel = 1; // 0..1
  public beatLevel = 1; // 0..1
  public eqGains: number[] = [...EQ_PRESETS['Mặc định']];
  public volume = 0.85;

  private syncInterval: number | null = null;
  private listeners = new Set<() => void>();

  constructor() {
    this.mainEl = new Audio();
    this.mainEl.crossOrigin = 'anonymous';
    this.mainEl.preload = 'metadata';

    this.beatEl = new Audio();
    this.beatEl.crossOrigin = 'anonymous';
    this.beatEl.preload = 'metadata';

    this.vocalEl = new Audio();
    this.vocalEl.crossOrigin = 'anonymous';
    this.vocalEl.preload = 'metadata';

    // Load saved EQ & volume
    try {
      const savedEq = localStorage.getItem('cadenza_eq_gains');
      if (savedEq) {
        const parsed = JSON.parse(savedEq);
        if (Array.isArray(parsed) && parsed.length === 10) {
          this.eqGains = parsed.map((n: unknown) => Number(n) || 0);
        }
      }
      const savedVol = localStorage.getItem('cadenza_volume');
      if (savedVol) {
        const v = Number(savedVol);
        if (Number.isFinite(v)) this.volume = Math.min(1, Math.max(0, v));
      }
    } catch {
      // ignore
    }

    const notify = () => this.emit();
    this.mainEl.addEventListener('timeupdate', notify);
    this.mainEl.addEventListener('loadedmetadata', notify);
    this.mainEl.addEventListener('play', notify);
    this.mainEl.addEventListener('pause', notify);
    this.mainEl.addEventListener('ended', () => {
      if (this.mode === 'standard') this.onEnded?.();
    });

    this.beatEl.addEventListener('timeupdate', () => {
      if (this.mode === 'stems') this.emit();
    });
    this.beatEl.addEventListener('loadedmetadata', () => {
      if (this.mode === 'stems') this.emit();
    });
    this.beatEl.addEventListener('ended', () => {
      if (this.mode === 'stems') this.onEnded?.();
    });
  }

  public onEnded: (() => void) | null = null;

  public subscribe(fn: () => void) {
    this.listeners.add(fn);
    return () => this.listeners.delete(fn);
  }

  private emit() {
    this.listeners.forEach((fn) => fn());
  }

  private ensureGraph() {
    if (this.graphReady) {
      if (this.ctx && this.ctx.state === 'suspended') {
        void this.ctx.resume().catch(() => {});
      }
      return;
    }

    const AudioCtx = window.AudioContext || (window as unknown as { webkitAudioContext: typeof AudioContext }).webkitAudioContext;
    this.ctx = new AudioCtx();

    const mainSrc = this.ctx.createMediaElementSource(this.mainEl);
    const beatSrc = this.ctx.createMediaElementSource(this.beatEl);
    const vocalSrc = this.ctx.createMediaElementSource(this.vocalEl);

    this.mainGain = this.ctx.createGain();
    this.beatGain = this.ctx.createGain();
    this.vocalGain = this.ctx.createGain();
    this.masterGain = this.ctx.createGain();

    this.mainGain.gain.value = 1;
    this.beatGain.gain.value = this.beatLevel;
    this.vocalGain.gain.value = this.vocalLevel;
    this.masterGain.gain.value = this.volume;

    // 10-band EQ chain
    this.filters = EQ_BANDS.map((freq, idx) => {
      const f = this.ctx!.createBiquadFilter();
      if (idx === 0) f.type = 'lowshelf';
      else if (idx === EQ_BANDS.length - 1) f.type = 'highshelf';
      else {
        f.type = 'peaking';
        f.Q.value = 0.9;
      }
      f.frequency.value = freq;
      f.gain.value = this.eqGains[idx] ?? 0;
      return f;
    });

    mainSrc.connect(this.mainGain);
    beatSrc.connect(this.beatGain);
    vocalSrc.connect(this.vocalGain);

    this.mainGain.connect(this.filters[0]);
    this.beatGain.connect(this.filters[0]);
    this.vocalGain.connect(this.filters[0]);

    for (let i = 0; i < this.filters.length - 1; i++) {
      this.filters[i].connect(this.filters[i + 1]);
    }
    this.filters[this.filters.length - 1].connect(this.masterGain);
    this.masterGain.connect(this.ctx.destination);

    this.graphReady = true;
  }

  private startStemSync() {
    this.stopStemSync();
    this.syncInterval = window.setInterval(() => {
      if (this.mode !== 'stems' || this.beatEl.paused) return;
      const drift = Math.abs(this.vocalEl.currentTime - this.beatEl.currentTime);
      if (drift > 0.045) {
        try {
          this.vocalEl.currentTime = this.beatEl.currentTime;
        } catch {
          // ignore
        }
      }
    }, 300);
  }

  private stopStemSync() {
    if (this.syncInterval !== null) {
      window.clearInterval(this.syncInterval);
      this.syncInterval = null;
    }
  }

  public async playStandard(url: string) {
    this.ensureGraph();
    this.stopStemSync();
    this.beatEl.pause();
    this.vocalEl.pause();

    this.mode = 'standard';
    this.vocalLevel = 1;
    this.beatLevel = 1;
    this.mainEl.src = url;
    this.mainEl.load();
    await this.mainEl.play();
    this.emit();
  }

  private loadAudioWithLocalFallback(el: HTMLAudioElement, primaryUrl: string): Promise<void> {
    return new Promise<void>((res) => {
      let triedFallback = false;
      const timer = window.setTimeout(() => {
        cleanup();
        res();
      }, 4500);

      const onCanPlay = () => {
        cleanup();
        res();
      };

      const onError = () => {
        if (!triedFallback) {
          const fallback = toLocalFallbackAssetUrl(primaryUrl);
          if (fallback && fallback !== primaryUrl) {
            triedFallback = true;
            el.src = fallback;
            el.load();
            return;
          }
        }
        cleanup();
        res();
      };

      const cleanup = () => {
        window.clearTimeout(timer);
        el.removeEventListener('canplay', onCanPlay);
        el.removeEventListener('error', onError);
      };

      el.addEventListener('canplay', onCanPlay);
      el.addEventListener('error', onError);
      el.src = primaryUrl;
      el.load();
    });
  }

  public async switchToStems(beatUrl: string, vocalUrl: string, vocalLevel: number, beatLevel = 1) {
    this.ensureGraph();
    const pos = this.mode === 'standard' ? this.mainEl.currentTime : this.beatEl.currentTime;
    const wasPlaying = this.isPlaying || this.mode === 'standard';

    this.vocalLevel = vocalLevel;
    this.beatLevel = beatLevel;
    if (this.vocalGain) this.vocalGain.gain.value = vocalLevel;
    if (this.beatGain) this.beatGain.gain.value = beatLevel;

    if (this.mode !== 'stems' || this.beatEl.src !== beatUrl || this.vocalEl.src !== vocalUrl) {
      this.mainEl.pause();
      this.mode = 'stems';

      await Promise.all([
        this.loadAudioWithLocalFallback(this.beatEl, beatUrl),
        this.loadAudioWithLocalFallback(this.vocalEl, vocalUrl),
      ]);

      try {
        this.beatEl.currentTime = pos;
        this.vocalEl.currentTime = pos;
      } catch {
        // ignore seek before ready
      }

      if (wasPlaying) {
        await Promise.allSettled([this.beatEl.play(), this.vocalEl.play()]);
        this.startStemSync();
      }
    }

    this.emit();
  }

  public setStemLevels(vocalLevel: number, beatLevel = 1) {
    this.vocalLevel = Math.min(1.5, Math.max(0, vocalLevel));
    this.beatLevel = Math.min(1.5, Math.max(0, beatLevel));
    if (this.vocalGain) this.vocalGain.gain.value = this.vocalLevel;
    if (this.beatGain) this.beatGain.gain.value = this.beatLevel;
    this.emit();
  }

  public pause() {
    if (this.mode === 'stems') {
      this.beatEl.pause();
      this.vocalEl.pause();
      this.stopStemSync();
    } else {
      this.mainEl.pause();
    }
    this.emit();
  }

  public async resume() {
    this.ensureGraph();
    if (this.mode === 'stems') {
      await Promise.allSettled([this.beatEl.play(), this.vocalEl.play()]);
      this.startStemSync();
    } else if (this.mainEl.src) {
      await this.mainEl.play();
    }
    this.emit();
  }

  public stop() {
    this.stopStemSync();
    this.mainEl.pause();
    this.beatEl.pause();
    this.vocalEl.pause();
    try {
      this.mainEl.currentTime = 0;
      this.beatEl.currentTime = 0;
      this.vocalEl.currentTime = 0;
    } catch {
      // ignore
    }
    this.emit();
  }

  public seek(seconds: number) {
    const safe = Math.max(0, seconds);
    try {
      if (this.mode === 'stems') {
        this.beatEl.currentTime = safe;
        this.vocalEl.currentTime = safe;
      } else {
        this.mainEl.currentTime = safe;
      }
    } catch {
      // ignore
    }
    this.emit();
  }

  public setVolume(vol: number) {
    this.volume = Math.min(1, Math.max(0, vol));
    if (this.masterGain) this.masterGain.gain.value = this.volume;
    this.mainEl.volume = 1;
    this.beatEl.volume = 1;
    this.vocalEl.volume = 1;
    localStorage.setItem('cadenza_volume', String(this.volume));
    this.emit();
  }

  public setEqBand(index: number, gainDb: number) {
    if (index < 0 || index >= 10) return;
    const clamped = Math.min(15, Math.max(-15, gainDb));
    this.eqGains[index] = clamped;
    if (this.filters[index]) {
      this.filters[index].gain.value = clamped;
    }
    localStorage.setItem('cadenza_eq_gains', JSON.stringify(this.eqGains));
    this.emit();
  }

  public applyEqPreset(presetName: string) {
    const gains = EQ_PRESETS[presetName];
    if (!gains) return;
    this.eqGains = [...gains];
    gains.forEach((g, idx) => {
      if (this.filters[idx]) this.filters[idx].gain.value = g;
    });
    localStorage.setItem('cadenza_eq_gains', JSON.stringify(this.eqGains));
    this.emit();
  }

  public get isPlaying(): boolean {
    return this.mode === 'stems' ? !this.beatEl.paused : !this.mainEl.paused;
  }

  public get currentTime(): number {
    return this.mode === 'stems' ? this.beatEl.currentTime || 0 : this.mainEl.currentTime || 0;
  }

  public get duration(): number {
    const d = this.mode === 'stems' ? this.beatEl.duration : this.mainEl.duration;
    return Number.isFinite(d) ? d : 0;
  }
}

export const audioEngine = new WebAudioEngine();
