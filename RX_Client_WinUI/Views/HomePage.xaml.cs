using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RX_Client_WinUI.Services;
using Shared.DTOs;

namespace RX_Client_WinUI.Views
{
    public sealed partial class HomePage : Page
    {
        private SongDto? _featured;
        private int _selectedGenreId;

        public HomePage()
        {
            InitializeComponent();
            Loaded += (_, _) => Render();
        }

        private void Render()
        {
            var songs = SessionState.Songs;
            _featured = songs.FirstOrDefault(s => s.HasStems && !s.IsLocked) ?? songs.FirstOrDefault();
            if (_featured != null)
            {
                HeroCover.Child = UiFactory.LoadImage(_featured.ThumbnailUrl, 156, 16);
                HeroTitle.Text = _featured.Title;
                HeroSub.Text = $"{_featured.ArtistName} • {_featured.AlbumName} • {UiFactory.FormatDuration(_featured.Duration)}";
            }

            KaraokeGrid.Items.Clear();
            foreach (var s in songs.Where(x => x.HasStems))
            {
                KaraokeGrid.Items.Add(BuildMiniCard(s, "#38BDF8"));
            }

            ExclusiveGrid.Items.Clear();
            foreach (var s in songs.Where(x => x.IsExclusive))
            {
                ExclusiveGrid.Items.Add(BuildMiniCard(s, "#F59E0B"));
            }

            AlbumsGrid.Items.Clear();
            foreach (var album in SessionState.Albums)
            {
                var panel = new StackPanel { Width = 176, Spacing = 8, Padding = new Thickness(12) };
                panel.Children.Add(UiFactory.CreateRoundedImage(album.CoverImageUrl, 152, 12));
                panel.Children.Add(new TextBlock { Text = album.Title, FontSize = 13, FontWeight = FontWeights.Bold, Foreground = UiFactory.Brush("#FFFFFF"), TextTrimming = TextTrimming.CharacterEllipsis });
                panel.Children.Add(new TextBlock { Text = $"{album.ArtistName} • {album.SongCount} bài", FontSize = 11, Foreground = UiFactory.Brush("#A1A1AA"), TextTrimming = TextTrimming.CharacterEllipsis });

                var btn = new Button
                {
                    Content = panel,
                    Background = UiFactory.Brush("#CC161621"),
                    BorderBrush = UiFactory.Brush("#22FFFFFF"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(14),
                    Padding = new Thickness(0),
                    Margin = new Thickness(0, 0, 12, 12)
                };
                var albumSongs = album.Songs;
                btn.Click += async (_, _) =>
                {
                    if (albumSongs.Count > 0 && App.MainWindow is MainWindow mw)
                        await mw.PlaySongAndNotifyAsync(albumSongs[0], albumSongs);
                };
                AlbumsGrid.Items.Add(btn);
            }

            GenrePills.Children.Clear();
            AddGenrePill("Tất cả", 0);
            foreach (var g in SessionState.Genres)
            {
                AddGenrePill($"{g.Name} ({g.SongCount})", g.Id);
            }

            RenderSongsList();
        }

        private Border BuildMiniCard(SongDto s, string accentHex)
        {
            var grid = new Grid { ColumnSpacing = 12, Width = 280, Padding = new Thickness(12) };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var cover = UiFactory.CreateRoundedImage(s.ThumbnailUrl, 58, 10);
            Grid.SetColumn(cover, 0);
            grid.Children.Add(cover);

            var info = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 3 };
            info.Children.Add(new TextBlock { Text = s.Title, FontSize = 13, FontWeight = FontWeights.Bold, Foreground = UiFactory.Brush("#F4F4F5"), TextTrimming = TextTrimming.CharacterEllipsis });
            info.Children.Add(new TextBlock { Text = s.ArtistName, FontSize = 11, Foreground = UiFactory.Brush("#A1A1AA"), TextTrimming = TextTrimming.CharacterEllipsis });
            info.Children.Add(UiFactory.CreateBadge(
                s.IsLocked ? "CẦN AUDIOPHILE" : (s.HasStems ? "BEAT + VOCAL WAV" : "LOSSLESS"),
                "#22FFFFFF",
                accentHex,
                "#44FFFFFF",
                s.IsLocked ? "Lock" : (s.HasStems ? "Mic" : "Crown")));
            Grid.SetColumn(info, 1);
            grid.Children.Add(info);

            var btn = new Button
            {
                Content = grid,
                Background = UiFactory.Brush("#CC161621"),
                BorderBrush = UiFactory.Brush("#22FFFFFF"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(0),
                Margin = new Thickness(0, 0, 10, 10)
            };
            btn.Click += async (_, _) =>
            {
                if (App.MainWindow is MainWindow mw) await mw.PlaySongAndNotifyAsync(s, SessionState.Songs);
            };
            return new Border { Child = btn };
        }

        private void AddGenrePill(string text, int id)
        {
            bool active = _selectedGenreId == id;
            var btn = new Button
            {
                Content = text,
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(14, 6, 14, 6),
                FontSize = 12,
                Background = active ? UiFactory.Brush("#F59E0B") : UiFactory.Brush("#14FFFFFF"),
                Foreground = active ? UiFactory.Brush("#09090B") : UiFactory.Brush("#E4E4E7"),
                BorderThickness = new Thickness(0)
            };
            btn.Click += (_, _) =>
            {
                _selectedGenreId = id;
                Render();
            };
            GenrePills.Children.Add(btn);
        }

        private void RenderSongsList()
        {
            SongListPanel.Children.Clear();
            var filtered = _selectedGenreId == 0
                ? SessionState.Songs
                : SessionState.Songs.Where(s => s.GenreId == _selectedGenreId).ToList();

            for (int i = 0; i < filtered.Count; i++)
            {
                var row = UiFactory.CreateSongRow(
                    filtered[i],
                    i,
                    async song => { if (App.MainWindow is MainWindow mw) await mw.PlaySongAndNotifyAsync(song, filtered); },
                    async song => { if (App.MainWindow is MainWindow mw) await mw.ShowAddToPlaylistDialogAsync(song); });
                SongListPanel.Children.Add(row);
            }
        }

        private async void HeroPlayBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_featured != null && App.MainWindow is MainWindow mw)
                await mw.PlaySongAndNotifyAsync(_featured, SessionState.Songs);
        }

        private async void HeroKaraokeBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_featured != null && App.MainWindow is MainWindow mw)
            {
                await mw.PlaySongAndNotifyAsync(_featured, SessionState.Songs);
                mw.NavigateTo(typeof(NowPlayingPage));
            }
        }
    }
}
