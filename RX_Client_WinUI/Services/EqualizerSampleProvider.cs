using NAudio.Dsp;
using NAudio.Wave;

namespace RX_Client_WinUI.Services
{
    public class EqualizerSampleProvider : ISampleProvider
    {
        public static readonly float[] Bands = { 31, 62, 125, 250, 500, 1000, 2000, 4000, 8000, 16000 };
        public static readonly string[] Labels = { "31Hz", "62Hz", "125Hz", "250Hz", "500Hz", "1K", "2K", "4K", "8K", "16K" };

        public static readonly Dictionary<string, float[]> Presets = new()
        {
            ["Mặc định"] = new float[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
            ["Bass Boost"] = new float[] { 7, 6, 5, 2, 0, -1, 0, 1, 2, 2 },
            ["Giọng hát"] = new float[] { -3, -2, -1, 2, 5, 5, 4, 2, 0, -1 },
            ["Audiophile"] = new float[] { 3, 2, 0, -1, 0, 1, 2, 3, 4, 3 },
            ["Rock"] = new float[] { 5, 4, 2, -1, -2, 0, 2, 4, 5, 5 },
            ["Pop"] = new float[] { -1, 2, 4, 4, 2, 0, -1, 1, 2, 3 }
        };

        private readonly ISampleProvider _source;
        private readonly BiQuadFilter[,] _filters;
        private readonly float[] _gains;
        private readonly int _channels;
        private readonly object _lock = new();

        public WaveFormat WaveFormat => _source.WaveFormat;

        public EqualizerSampleProvider(ISampleProvider source, float[] initialGains)
        {
            _source = source;
            _channels = source.WaveFormat.Channels;
            _filters = new BiQuadFilter[_channels, Bands.Length];
            _gains = new float[Bands.Length];
            Array.Copy(initialGains, _gains, Math.Min(initialGains.Length, Bands.Length));
            RebuildAll();
        }

        private void RebuildAll()
        {
            for (int b = 0; b < Bands.Length; b++) RebuildBand(b);
        }

        private void RebuildBand(int band)
        {
            for (int ch = 0; ch < _channels; ch++)
            {
                if (band == 0)
                    _filters[ch, band] = BiQuadFilter.LowShelf(WaveFormat.SampleRate, Bands[band], 1, _gains[band]);
                else if (band == Bands.Length - 1)
                    _filters[ch, band] = BiQuadFilter.HighShelf(WaveFormat.SampleRate, Bands[band], 1, _gains[band]);
                else
                    _filters[ch, band] = BiQuadFilter.PeakingEQ(WaveFormat.SampleRate, Bands[band], 0.9f, _gains[band]);
            }
        }

        public void UpdateGain(int bandIndex, float gainDb)
        {
            if (bandIndex < 0 || bandIndex >= Bands.Length) return;
            lock (_lock)
            {
                _gains[bandIndex] = Math.Clamp(gainDb, -15f, 15f);
                RebuildBand(bandIndex);
            }
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int samplesRead = _source.Read(buffer, offset, count);
            lock (_lock)
            {
                for (int n = 0; n < samplesRead; n += _channels)
                {
                    for (int ch = 0; ch < _channels; ch++)
                    {
                        float s = buffer[offset + n + ch];
                        for (int band = 0; band < Bands.Length; band++)
                        {
                            s = _filters[ch, band].Transform(s);
                        }
                        buffer[offset + n + ch] = s;
                    }
                }
            }
            return samplesRead;
        }
    }
}
