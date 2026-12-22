using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RX_Client_WinUI.Services;

namespace RX_Client_WinUI.Views
{
    public sealed partial class NowPlayingPage : Page
    {
        private int _renderedSongId = -1;
        private int _lastLyricIdx = -2;
        private bool _updatingSlider;
        private List<LrcLine> _lines = new();
        private bool _synced;

        public NowPlayingPage()
        {
            InitializeComponent();
            Loaded += (_, _) =>
            {
                App.Audio.StateChanged += OnAudioChanged;
                SessionState.AmbientGlowChanged += OnGlowChanged;
                ApplyCoverBorderGlow();
                RefreshAll();
            };
            Unloaded += (_, _) =>
            {
                App.Audio.StateChanged -= OnAudioChanged;
                SessionState.AmbientGlowChanged -= OnGlowChanged;
            };
        }

        private void OnGlowChanged() => DispatcherQueue.TryEnqueue(ApplyCoverBorderGlow);

        private void ApplyCoverBorderGlow()
        {
            CoverBorder.BorderBrush = SessionState.AmbientGlowEnabled
                ? UiFactory.Brush("#55F59E0B")
                : UiFactory.Brush("#1EFFFFFF");
        }

        private void Collapse_Click(object sender, RoutedEventArgs e)
        {
            if (App.MainWindow is MainWindow mw) mw.ToggleNowPlaying();
        }

        private void OnAudioChanged()
        {
            DispatcherQueue.TryEnqueue(RefreshAll);
        }

        private void RefreshAll()
        {
            var song = App.Audio.CurrentSong;
            if (song == null)
            {
                SongTitle.Text = "Chưa chọn bài hát";
                SongArtist.Text = "Chọn nhạc từ Trang chủ để thưởng thức";
                return;
            }

            if (_renderedSongId != song.Id)
            {
                _renderedSongId = song.Id;
                _lastLyricIdx = -2;
                CoverBorder.Child = UiFactory.LoadImage(song.ThumbnailUrl, 360, 22);
                SongTitle.Text = song.Title;
                SongArtist.Text = $"{song.ArtistName} • {song.AlbumName}";

                VocalSlider.IsEnabled = song.HasStems;
                BtnBeatOnly.IsEnabled = song.HasStems;
                BtnFullVocal.IsEnabled = song.HasStems;
                StemHintText.Text = song.HasStems
                    ? "Kéo thanh trượt để hạ giọng ca sĩ xuống thành Beat Karaoke mà không ngắt nhạc."
                    : "Bài hát này chưa có file tách Beat / Vocal WAV.";

                (_synced, _lines) = LrcParser.Parse(song.Lyrics);
                RenderQueue();
                RenderInfo();
                RenderLyrics();
            }

            _updatingSlider = true;
            VocalSlider.Value = App.Audio.VocalMix * 100.0;
            VocalPctText.Text = $"{(int)(App.Audio.VocalMix * 100)}% Vocal";
            _updatingSlider = false;

            if (_synced)
            {
                int idx = LrcParser.FindActiveIndex(_lines, App.Audio.CurrentTime);
                if (idx != _lastLyricIdx)
                {
                    _lastLyricIdx = idx;
                    RenderLyrics();
                }
            }
        }

        private void RenderQueue()
        {
            QueuePanel.Children.Clear();
            var list = App.Audio.Queue.ToList();
            for (int i = 0; i < list.Count; i++)
            {
                QueuePanel.Children.Add(UiFactory.CreateSongRow(list[i], i, async s =>
                {
                    if (App.MainWindow is MainWindow mw) await mw.PlaySongAndNotifyAsync(s);
                }));
            }
        }

        private void RenderLyrics()
        {
            LyricsPanel.Children.Clear();
            if (_lines.Count == 0)
            {
                LyricsPanel.Children.Add(new TextBlock
                {
                    Text = "Lời bài hát đang được cập nhật...",
                    Foreground = UiFactory.Brush("#71717A"),
                    FontSize = 15,
                    Margin = new Thickness(0, 20, 0, 0)
                });
                return;
            }

            for (int i = 0; i < _lines.Count; i++)
            {
                var line = _lines[i];
                if (string.IsNullOrWhiteSpace(line.Text)) continue;
                bool active = _synced && i == _lastLyricIdx;
                var tb = new TextBlock
                {
                    Text = line.Text,
                    FontSize = active ? 22 : 17,
                    FontWeight = active ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = active ? UiFactory.Brush("#FCD34D") : UiFactory.Brush("#D4D4D8"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 2, 0, 2)
                };
                if (line.Time.HasValue)
                {
                    var seekTarget = line.Time.Value;
                    tb.Tapped += (_, _) => App.Audio.Seek(seekTarget);
                }
                LyricsPanel.Children.Add(tb);
            }
        }

        private void RenderInfo()
        {
            InfoPanel.Children.Clear();
            var s = App.Audio.CurrentSong;
            if (s == null) return;

            var items = new[]
            {
                ("Tên bài hát", s.Title),
                ("Nghệ sĩ", s.ArtistName),
                ("Album", s.AlbumName),
                ("Thể loại", s.GenreName),
                ("Thời lượng", UiFactory.FormatDuration(s.Duration)),
                ("Lượt nghe", UiFactory.FormatNumber(s.ListenCount)),
                ("Chất lượng gói hiện tại", $"{SessionState.Profile?.PlanName ?? "Standard"} ({SessionState.Profile?.MaxBitrate ?? 128} kbps)"),
                ("Hỗ trợ Karaoke Stem AI", s.HasStems ? "Có (Beat + Vocal WAV)" : "Chưa có"),
                ("Phân loại", s.IsExclusive ? "Độc quyền Audiophile" : "Phổ thông")
            };

            foreach (var (label, val) in items)
            {
                InfoPanel.Children.Add(new Border
                {
                    Background = UiFactory.Brush("#10FFFFFF"),
                    CornerRadius = new CornerRadius(12),
                    Padding = new Thickness(14, 10, 14, 10),
                    Child = new StackPanel
                    {
                        Spacing = 2,
                        Children =
                        {
                            new TextBlock { Text = label.ToUpperInvariant(), FontSize = 10, Foreground = UiFactory.Brush("#71717A") },
                            new TextBlock { Text = val, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = UiFactory.Brush("#FFFFFF") }
                        }
                    }
                });
            }
        }

        private void SwitchTab(int idx)
        {
            QueuePanel.Visibility = idx == 0 ? Visibility.Visible : Visibility.Collapsed;
            LyricsPanel.Visibility = idx == 1 ? Visibility.Visible : Visibility.Collapsed;
            InfoPanel.Visibility = idx == 2 ? Visibility.Visible : Visibility.Collapsed;

            Button[] tabs = { BtnTabQueue, BtnTabLyrics, BtnTabInfo };
            Controls.CadenzaIcon[] icons = { TabQueueIcon, TabLyricsIcon, TabInfoIcon };
            for (int i = 0; i < 3; i++)
            {
                bool active = i == idx;
                tabs[i].Background = active ? UiFactory.Brush("#F59E0B") : UiFactory.Brush("#14FFFFFF");
                tabs[i].Foreground = active ? UiFactory.Brush("#09090B") : UiFactory.Brush("#E4E4E7");
                icons[i].Foreground = active ? UiFactory.Brush("#09090B") : UiFactory.Brush("#D4D4D8");
            }
        }

        private void TabQueue_Click(object sender, RoutedEventArgs e) => SwitchTab(0);
        private void TabLyrics_Click(object sender, RoutedEventArgs e) => SwitchTab(1);
        private void TabInfo_Click(object sender, RoutedEventArgs e) => SwitchTab(2);

        private async void VocalSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            if (_updatingSlider) return;
            await App.Audio.SetVocalMixAsync((float)(e.NewValue / 100.0));
        }

        private async void BtnBeatOnly_Click(object sender, RoutedEventArgs e) => await App.Audio.SetVocalMixAsync(0f);
        private async void BtnFullVocal_Click(object sender, RoutedEventArgs e) => await App.Audio.SetVocalMixAsync(1f);
    }
}
