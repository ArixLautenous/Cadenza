using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace RX_Client_WinUI.Services
{
    public sealed class MashupAudioService : IDisposable
    {
        private readonly WaveOutEvent _output = new();
        private MediaFoundationReader? _beatReader;
        private MediaFoundationReader? _vocalReader;
        private VolumeSampleProvider? _beatVol;
        private VolumeSampleProvider? _vocalVol;

        public float BeatVolume { get; private set; } = 1.0f;
        public float VocalVolume { get; private set; } = 1.0f;
        public bool IsPlaying => _output.PlaybackState == PlaybackState.Playing;
        public TimeSpan CurrentTime => _beatReader?.CurrentTime ?? TimeSpan.Zero;
        public TimeSpan TotalTime => _beatReader?.TotalTime ?? TimeSpan.Zero;

        public async Task LoadAndPlayAsync(string beatUrl, string vocalUrl)
        {
            Stop();
            await Task.Run(() =>
            {
                _beatReader = new MediaFoundationReader(beatUrl);
                _vocalReader = new MediaFoundationReader(vocalUrl);

                var b = Ensure44kStereo(_beatReader);
                var v = Ensure44kStereo(_vocalReader);

                _beatVol = new VolumeSampleProvider(b) { Volume = BeatVolume };
                _vocalVol = new VolumeSampleProvider(v) { Volume = VocalVolume };

                var mixer = new MixingSampleProvider(new ISampleProvider[] { _beatVol, _vocalVol });
                _output.Init(mixer);
                _output.Play();
            });
        }

        private static ISampleProvider Ensure44kStereo(WaveStream stream)
        {
            var sp = stream.ToSampleProvider();
            if (sp.WaveFormat.SampleRate != 44100) sp = new WdlResamplingSampleProvider(sp, 44100);
            if (sp.WaveFormat.Channels == 1) sp = new MultiplexingSampleProvider(new[] { sp }, 2);
            return sp;
        }

        public void SetBeatVolume(float vol)
        {
            BeatVolume = Math.Clamp(vol, 0f, 1.5f);
            if (_beatVol != null) _beatVol.Volume = BeatVolume;
        }

        public void SetVocalVolume(float vol)
        {
            VocalVolume = Math.Clamp(vol, 0f, 1.5f);
            if (_vocalVol != null) _vocalVol.Volume = VocalVolume;
        }

        public void TogglePlayPause()
        {
            if (_beatReader == null) return;
            if (IsPlaying) _output.Pause();
            else _output.Play();
        }

        public void Seek(TimeSpan pos)
        {
            if (_beatReader != null && pos < _beatReader.TotalTime) _beatReader.CurrentTime = pos;
            if (_vocalReader != null && pos < _vocalReader.TotalTime) _vocalReader.CurrentTime = pos;
        }

        public void Stop()
        {
            _output.Stop();
            _beatReader?.Dispose();
            _vocalReader?.Dispose();
            _beatReader = null;
            _vocalReader = null;
            _beatVol = null;
            _vocalVol = null;
        }

        public void Dispose()
        {
            Stop();
            _output.Dispose();
        }
    }
}
