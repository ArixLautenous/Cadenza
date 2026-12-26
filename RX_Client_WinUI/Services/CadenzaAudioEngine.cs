using Microsoft.UI.Dispatching;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Shared.DTOs;
using System.Collections.ObjectModel;

namespace RX_Client_WinUI.Services
{
    public enum RepeatMode
    {
        Off,
        All,
        One
    }

    public sealed class CadenzaAudioEngine : IDisposable
    {
        private readonly WaveOutEvent _output;
        private MediaFoundationReader? _mainReader;
        private MediaFoundationReader? _beatReader;
        private MediaFoundationReader? _vocalReader;
        private VolumeSampleProvider? _beatVol;
        private VolumeSampleProvider? _vocalVol;
        private EqualizerSampleProvider? _equalizer;
        private DispatcherQueueTimer? _timer;
        private bool _suppressStop;
        private readonly Random _rng = new();

        public ObservableCollection<SongDto> Queue { get; } = new();
        public int CurrentIndex { get; private set; } = -1;
        public SongDto? CurrentSong => CurrentIndex >= 0 && CurrentIndex < Queue.Count ? Queue[CurrentIndex] : null;
        public bool IsPlaying => _output.PlaybackState == PlaybackState.Playing;
        public bool IsStemMode { get; private set; }
        public bool Shuffle { get; set; }
        public RepeatMode Repeat { get; set; } = RepeatMode.Off;
        public float VocalMix { get; private set; } = 1.0f;
        public float Volume { get; private set; } = 0.85f;
        public float[] EqGains { get; } = new float[10];

        public TimeSpan CurrentTime => IsStemMode
            ? (_beatReader?.CurrentTime ?? TimeSpan.Zero)
            : (_mainReader?.CurrentTime ?? TimeSpan.Zero);

        public TimeSpan TotalTime => IsStemMode
            ? (_beatReader?.TotalTime ?? TimeSpan.FromSeconds(CurrentSong?.Duration ?? 0))
            : (_mainReader?.TotalTime ?? TimeSpan.FromSeconds(CurrentSong?.Duration ?? 0));

        public event Action? StateChanged;
        public event Action<string>? ErrorOccurred;

        public CadenzaAudioEngine()
        {
            _output = new WaveOutEvent { Volume = Volume };
            _output.PlaybackStopped += OnPlaybackStopped;
        }

        public void AttachDispatcher(DispatcherQueue queue)
        {
            _timer = queue.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(250);
            _timer.Tick += (_, _) =>
            {
                if (IsPlaying) StateChanged?.Invoke();
            };
        }

        private async void OnPlaybackStopped(object? sender, StoppedEventArgs e)
        {
            if (_suppressStop) return;
            if (CurrentSong != null && TotalTime.TotalSeconds > 1 && CurrentTime >= TotalTime - TimeSpan.FromMilliseconds(400))
            {
                await NextAsync();
            }
            else
            {
                StateChanged?.Invoke();
            }
        }

        public async Task PlaySongAsync(SongDto song, IEnumerable<SongDto>? contextQueue = null)
        {
            if (song.IsLocked)
            {
                ErrorOccurred?.Invoke("Bài hát độc quyền — Hãy nâng cấp gói Audiophile để nghe bản Lossless này.");
                return;
            }

            if (contextQueue != null)
            {
                Queue.Clear();
                foreach (var item in contextQueue) Queue.Add(item);
            }

            int idx = -1;
            for (int i = 0; i < Queue.Count; i++)
            {
                if (Queue[i].Id == song.Id) { idx = i; break; }
            }
            if (idx == -1)
            {
                Queue.Insert(0, song);
                idx = 0;
            }

            CurrentIndex = idx;
            VocalMix = 1.0f;
            IsStemMode = false;

            await StartStreamAsync(SessionState.BuildStreamUrl(song.Id));
        }

        private async Task StartStreamAsync(string url)
        {
            StopInternal(suppress: true);
            await Task.Run(() =>
            {
                try
                {
                    _mainReader = new MediaFoundationReader(url);
                    var sp = _mainReader.ToSampleProvider();
                    _equalizer = new EqualizerSampleProvider(sp, EqGains);
                    _output.Init(_equalizer);
                    _output.Volume = Volume;
                    _output.Play();
                }
                catch (Exception ex)
                {
                    ErrorOccurred?.Invoke($"Không thể phát luồng nhạc: {ex.Message}");
                }
            });
            _timer?.Start();
            StateChanged?.Invoke();
        }

        public async Task SetVocalMixAsync(float level)
        {
            VocalMix = Math.Clamp(level, 0f, 1f);
            var song = CurrentSong;
            if (song == null || !song.HasStems || string.IsNullOrEmpty(song.InstrumentalUrl) || string.IsNullOrEmpty(song.VocalUrl))
            {
                StateChanged?.Invoke();
                return;
            }

            if (IsStemMode && _vocalVol != null)
            {
                _vocalVol.Volume = VocalMix;
                StateChanged?.Invoke();
                return;
            }

            // Switch seamlessly to dual stem mix preserving position
            var savedPos = CurrentTime;
            StopInternal(suppress: true);
            IsStemMode = true;

            await Task.Run(() =>
            {
                try
                {
                    _beatReader = OpenMediaReaderWithFallback(song.InstrumentalUrl);
                    _vocalReader = OpenMediaReaderWithFallback(song.VocalUrl);

                    if (savedPos > TimeSpan.Zero && savedPos < _beatReader.TotalTime)
                        _beatReader.CurrentTime = savedPos;
                    if (savedPos > TimeSpan.Zero && savedPos < _vocalReader.TotalTime)
                        _vocalReader.CurrentTime = savedPos;

                    var beatSp = Ensure44kStereo(_beatReader);
                    var vocalSp = Ensure44kStereo(_vocalReader);

                    _beatVol = new VolumeSampleProvider(beatSp) { Volume = 1.0f };
                    _vocalVol = new VolumeSampleProvider(vocalSp) { Volume = VocalMix };

                    var mixer = new MixingSampleProvider(new ISampleProvider[] { _beatVol, _vocalVol });
                    _equalizer = new EqualizerSampleProvider(mixer, EqGains);
                    _output.Init(_equalizer);
                    _output.Volume = Volume;
                    _output.Play();
                }
                catch (Exception ex)
                {
                    IsStemMode = false;
                    ErrorOccurred?.Invoke($"Không thể bật Live Karaoke Stem: {ex.Message}");
                }
            });

            _timer?.Start();
            StateChanged?.Invoke();
        }

        private static MediaFoundationReader OpenMediaReaderWithFallback(string url)
        {
            try
            {
                return new MediaFoundationReader(url);
            }
            catch
            {
                var fallback = SessionState.ToLocalFallbackAssetUrl(url);
                if (!string.IsNullOrWhiteSpace(fallback) && !string.Equals(fallback, url, StringComparison.OrdinalIgnoreCase))
                {
                    return new MediaFoundationReader(fallback);
                }
                throw;
            }
        }

        private static ISampleProvider Ensure44kStereo(WaveStream stream)
        {
            var sp = stream.ToSampleProvider();
            if (sp.WaveFormat.SampleRate != 44100)
                sp = new WdlResamplingSampleProvider(sp, 44100);
            if (sp.WaveFormat.Channels == 1)
                sp = new MultiplexingSampleProvider(new[] { sp }, 2);
            return sp;
        }

        public void TogglePlayPause()
        {
            if (CurrentSong == null) return;
            if (IsPlaying)
            {
                _output.Pause();
                _timer?.Stop();
            }
            else
            {
                _output.Play();
                _timer?.Start();
            }
            StateChanged?.Invoke();
        }

        public void Pause()
        {
            _output.Pause();
            _timer?.Stop();
            StateChanged?.Invoke();
        }

        public async Task NextAsync()
        {
            if (Queue.Count == 0) return;
            if (Repeat == RepeatMode.One && CurrentSong != null)
            {
                Seek(TimeSpan.Zero);
                _output.Play();
                _timer?.Start();
                StateChanged?.Invoke();
                return;
            }

            int nextIdx = CurrentIndex + 1;
            if (Shuffle && Queue.Count > 1)
            {
                do { nextIdx = _rng.Next(Queue.Count); } while (nextIdx == CurrentIndex);
            }
            else if (nextIdx >= Queue.Count)
            {
                if (Repeat == RepeatMode.All) nextIdx = 0;
                else { Stop(); return; }
            }

            await PlaySongAsync(Queue[nextIdx]);
        }

        public async Task PreviousAsync()
        {
            if (Queue.Count == 0) return;
            if (CurrentTime.TotalSeconds > 3)
            {
                Seek(TimeSpan.Zero);
                return;
            }
            int prevIdx = CurrentIndex > 0 ? CurrentIndex - 1 : Queue.Count - 1;
            await PlaySongAsync(Queue[prevIdx]);
        }

        public void Seek(TimeSpan position)
        {
            if (position < TimeSpan.Zero) position = TimeSpan.Zero;
            if (IsStemMode)
            {
                if (_beatReader != null && position < _beatReader.TotalTime) _beatReader.CurrentTime = position;
                if (_vocalReader != null && position < _vocalReader.TotalTime) _vocalReader.CurrentTime = position;
            }
            else if (_mainReader != null && position < _mainReader.TotalTime)
            {
                _mainReader.CurrentTime = position;
            }
            StateChanged?.Invoke();
        }

        public void SetVolume(float vol)
        {
            Volume = Math.Clamp(vol, 0f, 1f);
            _output.Volume = Volume;
            StateChanged?.Invoke();
        }

        public void SetEqBand(int index, float gainDb)
        {
            if (index < 0 || index >= 10) return;
            EqGains[index] = Math.Clamp(gainDb, -15f, 15f);
            _equalizer?.UpdateGain(index, EqGains[index]);
            StateChanged?.Invoke();
        }

        public void ApplyEqPreset(string name)
        {
            if (!EqualizerSampleProvider.Presets.TryGetValue(name, out var values)) return;
            for (int i = 0; i < 10; i++)
            {
                EqGains[i] = values[i];
                _equalizer?.UpdateGain(i, values[i]);
            }
            StateChanged?.Invoke();
        }

        public void Stop()
        {
            StopInternal(suppress: true);
            StateChanged?.Invoke();
        }

        private void StopInternal(bool suppress)
        {
            _suppressStop = suppress;
            _timer?.Stop();
            _output.Stop();
            _mainReader?.Dispose();
            _mainReader = null;
            _beatReader?.Dispose();
            _beatReader = null;
            _vocalReader?.Dispose();
            _vocalReader = null;
            _beatVol = null;
            _vocalVol = null;
            _equalizer = null;
            _suppressStop = false;
        }

        public void Dispose()
        {
            StopInternal(suppress: true);
            _output.Dispose();
        }
    }
}
