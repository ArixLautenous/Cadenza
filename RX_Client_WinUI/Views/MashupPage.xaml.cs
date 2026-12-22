using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RX_Client_WinUI.Services;
using Shared.DTOs;

namespace RX_Client_WinUI.Views
{
    public sealed partial class MashupPage : Page
    {
        private List<SongDto> _stemSongs = new();
        private DispatcherQueueTimer? _timer;
        private bool _updatingSeek;

        public MashupPage()
        {
            InitializeComponent();
            Loaded += (_, _) =>
            {
                LoadStems();
                _timer = DispatcherQueue.CreateTimer();
                _timer.Interval = TimeSpan.FromMilliseconds(300);
                _timer.Tick += (_, _) => UpdateTimeline();
                _timer.Start();
            };
            Unloaded += (_, _) => _timer?.Stop();
        }

        private void UpdateTimeline()
        {
            _updatingSeek = true;
            var total = Math.Max(1, App.Mashup.TotalTime.TotalSeconds);
            var cur = Math.Clamp(App.Mashup.CurrentTime.TotalSeconds, 0, total);
            MashupSeekSlider.Maximum = total;
            MashupSeekSlider.Value = cur;
            MashupCurTime.Text = UiFactory.FormatDuration(cur);
            MashupTotTime.Text = UiFactory.FormatDuration(App.Mashup.TotalTime.TotalSeconds);
            _updatingSeek = false;
        }

        private void MashupSeekSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            if (_updatingSeek || App.Mashup.TotalTime.TotalSeconds <= 0) return;
            if (Math.Abs(e.NewValue - App.Mashup.CurrentTime.TotalSeconds) > 1.2)
            {
                App.Mashup.Seek(TimeSpan.FromSeconds(e.NewValue));
            }
        }

        private void LoadStems()
        {
            _stemSongs = SessionState.Songs.Where(s => s.HasStems && !s.IsLocked).ToList();
            var labels = _stemSongs.Select(s => $"{s.Title} — {s.ArtistName}").ToList();
            ComboBeat.ItemsSource = labels;
            ComboVocal.ItemsSource = labels;
            if (_stemSongs.Count > 0)
            {
                ComboBeat.SelectedIndex = 0;
                ComboVocal.SelectedIndex = _stemSongs.Count > 1 ? 1 : 0;
                StatusText.Text = $"Tìm thấy {_stemSongs.Count} bài hỗ trợ Stem AI.";
            }
            else
            {
                StatusText.Text = "Chưa có bài hát nào có Stem khả dụng.";
            }
        }

        private async void BtnMixPlay_Click(object sender, RoutedEventArgs e)
        {
            if (ComboBeat.SelectedIndex < 0 || ComboVocal.SelectedIndex < 0) return;
            var beat = _stemSongs[ComboBeat.SelectedIndex];
            var vocal = _stemSongs[ComboVocal.SelectedIndex];
            if (string.IsNullOrEmpty(beat.InstrumentalUrl) || string.IsNullOrEmpty(vocal.VocalUrl)) return;

            App.Audio.Pause();
            BtnMixPlay.IsEnabled = false;
            StatusText.Text = "Đang nạp 2 luồng WAV...";
            try
            {
                await App.Mashup.LoadAndPlayAsync(beat.InstrumentalUrl, vocal.VocalUrl);
                StatusText.Text = $"Đang phát: {beat.Title} (Beat) + {vocal.Title} (Vocal)";
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Lỗi: {ex.Message}";
            }
            finally
            {
                BtnMixPlay.IsEnabled = true;
            }
        }

        private void BtnToggle_Click(object sender, RoutedEventArgs e) => App.Mashup.TogglePlayPause();

        private void BtnStop_Click(object sender, RoutedEventArgs e)
        {
            App.Mashup.Stop();
            StatusText.Text = "Đã dừng.";
        }

        private void BeatVolSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            App.Mashup.SetBeatVolume((float)(e.NewValue / 100.0));
            if (BeatVolLabel != null) BeatVolLabel.Text = $"{(int)e.NewValue}%";
        }

        private void VocalVolSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            App.Mashup.SetVocalVolume((float)(e.NewValue / 100.0));
            if (VocalVolLabel != null) VocalVolLabel.Text = $"{(int)e.NewValue}%";
        }
    }
}
