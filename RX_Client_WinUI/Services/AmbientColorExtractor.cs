using System.Collections.Concurrent;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.UI;

namespace RX_Client_WinUI.Services
{
    public static class AmbientColorExtractor
    {
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };
        private static readonly ConcurrentDictionary<string, (Color Primary, Color Secondary)> Cache = new();

        public static readonly (Color Primary, Color Secondary) DefaultColors = (
            Color.FromArgb(0x42, 0xF5, 0x9E, 0x0B),
            Color.FromArgb(0x28, 0x38, 0xBD, 0xF8)
        );

        public static async Task<(Color Primary, Color Secondary)> ExtractAsync(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
                return DefaultColors;

            if (Cache.TryGetValue(imageUrl, out var cached))
                return cached;

            try
            {
                var bytes = await FetchImageBytesWithFallbackAsync(imageUrl);
                using var stream = new InMemoryRandomAccessStream();
                using (var writer = new DataWriter(stream))
                {
                    writer.WriteBytes(bytes);
                    await writer.StoreAsync();
                    writer.DetachStream();
                }
                stream.Seek(0);

                var decoder = await BitmapDecoder.CreateAsync(stream);
                var transform = new BitmapTransform { ScaledWidth = 16, ScaledHeight = 16 };
                var pixelData = await decoder.GetPixelDataAsync(
                    BitmapPixelFormat.Bgra8,
                    BitmapAlphaMode.Straight,
                    transform,
                    ExifOrientationMode.IgnoreExifOrientation,
                    ColorManagementMode.DoNotColorManage);

                var pixels = pixelData.DetachPixelData();
                long r1 = 0, g1 = 0, b1 = 0, c1 = 0;
                long r2 = 0, g2 = 0, b2 = 0, c2 = 0;

                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        int idx = (y * 16 + x) * 4;
                        byte b = pixels[idx];
                        byte g = pixels[idx + 1];
                        byte r = pixels[idx + 2];

                        if (x < 8)
                        {
                            r1 += r; g1 += g; b1 += b; c1++;
                        }
                        else
                        {
                            r2 += r; g2 += g; b2 += b; c2++;
                        }
                    }
                }

                var result = (
                    Primary: c1 > 0
                        ? Color.FromArgb(0x4A, (byte)(r1 / c1), (byte)(g1 / c1), (byte)(b1 / c1))
                        : DefaultColors.Primary,
                    Secondary: c2 > 0
                        ? Color.FromArgb(0x32, (byte)(r2 / c2), (byte)(g2 / c2), (byte)(b2 / c2))
                        : DefaultColors.Secondary
                );

                Cache[imageUrl] = result;
                return result;
            }
            catch
            {
                return DefaultColors;
            }
        }

        private static async Task<byte[]> FetchImageBytesWithFallbackAsync(string imageUrl)
        {
            try
            {
                return await Http.GetByteArrayAsync(imageUrl);
            }
            catch
            {
                var fallback = SessionState.ToLocalFallbackAssetUrl(imageUrl);
                if (!string.IsNullOrWhiteSpace(fallback) && !string.Equals(fallback, imageUrl, StringComparison.OrdinalIgnoreCase))
                {
                    return await Http.GetByteArrayAsync(fallback);
                }
                throw;
            }
        }
    }
}
