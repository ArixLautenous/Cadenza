/**
 * Dedicated dual-deck Web Audio mixer for Phòng Thí Nghiệm Mashup.
 */
class WebMashupEngine {
  private ctx: AudioContext | null = null;
  private beatEl: HTMLAudioElement;
  private vocalEl: HTMLAudioElement;
  private beatGain: GainNode | null = null;
  private vocalGain: GainNode | null = null;
  private graphReady = false;
  private syncTimer: number | null = null;
  private listeners = new Set<() => void>();

  public beatVolume = 1.0;
  public vocalVolume = 1.0;

  constructor() {
    this.beatEl = new Audio();
    this.beatEl.crossOrigin = 'anonymous';
    this.beatEl.preload = 'metadata';

    this.vocalEl = new Audio();
    this.vocalEl.crossOrigin = 'anonymous';
    this.vocalEl.preload = 'metadata';

    const notify = () => this.emit();
    this.beatEl.addEventListener('timeupdate', notify);
    this.beatEl.addEventListener('loadedmetadata', notify);
    this.beatEl.addEventListener('play', notify);
    this.beatEl.addEventListener('pause', notify);
    this.beatEl.addEventListener('ended', () => {
      this.stop();
    });
  }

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

    const bSrc = this.ctx.createMediaElementSource(this.beatEl);
    const vSrc = this.ctx.createMediaElementSource(this.vocalEl);
    this.beatGain = this.ctx.createGain();
    this.vocalGain = this.ctx.createGain();
    this.beatGain.gain.value = this.beatVolume;
    this.vocalGain.gain.value = this.vocalVolume;

    bSrc.connect(this.beatGain);
    vSrc.connect(this.vocalGain);
    this.beatGain.connect(this.ctx.destination);
    this.vocalGain.connect(this.ctx.destination);

    this.graphReady = true;
  }

  private startSync() {
    this.stopSync();
    this.syncTimer = window.setInterval(() => {
      if (this.beatEl.paused) return;
      const drift = Math.abs(this.vocalEl.currentTime - this.beatEl.currentTime);
      if (drift > 0.06 && this.beatEl.currentTime < (this.vocalEl.duration || Infinity)) {
        try {
          this.vocalEl.currentTime = this.beatEl.currentTime;
        } catch {
          // ignore
        }
      }
    }, 350);
  }

  private stopSync() {
    if (this.syncTimer !== null) {
      window.clearInterval(this.syncTimer);
      this.syncTimer = null;
    }
  }

  public async loadAndPlay(beatUrl: string, vocalUrl: string) {
    this.ensureGraph();
    this.stop();

    this.beatEl.src = beatUrl;
    this.vocalEl.src = vocalUrl;
    this.beatEl.load();
    this.vocalEl.load();

    await Promise.all([
      new Promise<void>((res) => {
        const done = () => res();
        this.beatEl.addEventListener('canplay', done, { once: true });
        this.beatEl.addEventListener('error', done, { once: true });
        window.setTimeout(done, 4500);
      }),
      new Promise<void>((res) => {
        const done = () => res();
        this.vocalEl.addEventListener('canplay', done, { once: true });
        this.vocalEl.addEventListener('error', done, { once: true });
        window.setTimeout(done, 4500);
      }),
    ]);

    this.beatEl.currentTime = 0;
    this.vocalEl.currentTime = 0;
    await Promise.allSettled([this.beatEl.play(), this.vocalEl.play()]);
    this.startSync();
    this.emit();
  }

  public async togglePlayPause() {
    this.ensureGraph();
    if (!this.beatEl.src) return;
    if (this.isPlaying) {
      this.beatEl.pause();
      this.vocalEl.pause();
      this.stopSync();
    } else {
      await Promise.allSettled([this.beatEl.play(), this.vocalEl.play()]);
      this.startSync();
    }
    this.emit();
  }

  public stop() {
    this.stopSync();
    this.beatEl.pause();
    this.vocalEl.pause();
    try {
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
      this.beatEl.currentTime = safe;
      this.vocalEl.currentTime = Math.min(safe, this.vocalEl.duration || safe);
    } catch {
      // ignore
    }
    this.emit();
  }

  public setBeatVolume(vol: number) {
    this.beatVolume = Math.min(1.5, Math.max(0, vol));
    if (this.beatGain) this.beatGain.gain.value = this.beatVolume;
    this.emit();
  }

  public setVocalVolume(vol: number) {
    this.vocalVolume = Math.min(1.5, Math.max(0, vol));
    if (this.vocalGain) this.vocalGain.gain.value = this.vocalVolume;
    this.emit();
  }

  public get isPlaying(): boolean {
    return !this.beatEl.paused;
  }

  public get currentTime(): number {
    return this.beatEl.currentTime || 0;
  }

  public get duration(): number {
    return Number.isFinite(this.beatEl.duration) ? this.beatEl.duration : 0;
  }
}

export const mashupEngine = new WebMashupEngine();
