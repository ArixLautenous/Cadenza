using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using RX_Client_WinUI.Controls;
using RX_Client_WinUI.Services;
using RX_Client_WinUI.Views;
using Shared.DTOs;
using Windows.System;

namespace RX_Client_WinUI
{
    public sealed partial class MainWindow : Window
    {
        private bool _updatingSeek;
        private int _lastCoverSongId = -1;
        private Type _currentPageType = typeof(HomePage);
        private object? _currentPageParam;
        private Type _previousPageType = typeof(HomePage);
        private object? _previousPageParam;
        private double _lastNonZeroVolume = 85;

        public MainWindow()
        {
            InitializeComponent();
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);

            try
            {
                var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "cadenza.ico");
                if (File.Exists(iconPath))
                {
                    AppWindow.SetIcon(iconPath);
                }
            }
            catch { }

            if (Microsoft.UI.Composition.SystemBackdrops.MicaController.IsSupported())
            {
                SystemBackdrop = new MicaBackdrop { Kind = Microsoft.UI.Composition.SystemBackdrops.MicaKind.BaseAlt };
            }

            App.Audio.StateChanged += () => DispatcherQueue.TryEnqueue(UpdatePlayerBar);
            App.Audio.ErrorOccurred += msg => DispatcherQueue.TryEnqueue(() => ShowToast(msg, InfoBarSeverity.Error));
            SessionState.AmbientGlowChanged += () => DispatcherQueue.TryEnqueue(() => _ = ApplyAmbientGlowAsync());

            UpdateAmbientGlowToggleVisual();
            ShowAuth();
        }

        public void ShowToast(string message, InfoBarSeverity severity = InfoBarSeverity.Informational)
        {
            ToastBar.Message = message;
            ToastBar.Severity = severity;
            ToastBar.IsOpen = true;
            var timer = DispatcherQueue.CreateTimer();
            timer.Interval = TimeSpan.FromSeconds(3.5);
            timer.IsRepeating = false;
            timer.Tick += (_, _) => ToastBar.IsOpen = false;
            timer.Start();
        }

        public void ShowAuth()
        {
            AmbientGlowHost.Visibility = Visibility.Collapsed;
            ShellGrid.Visibility = Visibility.Collapsed;
            AuthHost.Visibility = Visibility.Visible;
            AuthHost.Content = new AuthPage(this);
        }

        public async Task EnterShellAsync()
        {
            try
            {
                await App.Api.RefreshAllAsync();
                RefreshHeaderAndSidebar();
                AuthHost.Visibility = Visibility.Collapsed;
                AuthHost.Content = null;
                ShellGrid.Visibility = Visibility.Visible;
                NavigateTo(typeof(HomePage));
                await ApplyAmbientGlowAsync();
            }
            catch (Exception ex)
            {
                ShowToast($"Lỗi tải dữ liệu: {ex.Message}", InfoBarSeverity.Error);
            }
        }

        public void RefreshHeaderAndSidebar()
        {
            var prof = SessionState.Profile;
            TopUserName.Text = prof?.Username ?? "User";
            SidebarPlanName.Text = prof?.PlanName ?? "Standard";
            SidebarBitrate.Text = $"{prof?.MaxBitrate ?? 128} kbps";
            NavArtist.Visibility = SessionState.IsArtist ? Visibility.Visible : Visibility.Collapsed;
        }

        public void NavigateTo(Type pageType, object? parameter = null)
        {
            if (pageType == typeof(NowPlayingPage) && _currentPageType != typeof(NowPlayingPage))
            {
                _previousPageType = _currentPageType;
                _previousPageParam = _currentPageParam;
            }
            else if (pageType != typeof(NowPlayingPage))
            {
                _previousPageType = pageType;
                _previousPageParam = parameter;
            }

            _currentPageType = pageType;
            _currentPageParam = parameter;
            ContentFrame.Navigate(pageType, parameter);
            HighlightNav(pageType);
            UpdateNowPlayingButtonHighlight();
        }

        public void ToggleNowPlaying()
        {
            if (_currentPageType == typeof(NowPlayingPage))
            {
                NavigateTo(_previousPageType ?? typeof(HomePage), _previousPageParam);
            }
            else
            {
                NavigateTo(typeof(NowPlayingPage));
            }
        }

        private void UpdateNowPlayingButtonHighlight()
        {
            bool active = _currentPageType == typeof(NowPlayingPage);
            BtnNowPlayingBar.Background = active ? UiFactory.Brush("#1FF59E0B") : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            BtnNowPlayingBar.BorderBrush = active ? UiFactory.Brush("#55F59E0B") : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            BtnKaraoke.Background = active ? UiFactory.Brush("#3338BDF8") : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        }

        private void HighlightNav(Type pageType)
        {
            Button[] all = { NavHome, NavSearch, NavLibrary, NavMashup, NavArtist, NavProfile, NavSettings };
            foreach (var b in all)
            {
                b.Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
                b.Foreground = UiFactory.Brush("#A1A1AA");
            }

            Button? active = pageType.Name switch
            {
                nameof(HomePage) => NavHome,
                nameof(SearchPage) => NavSearch,
                nameof(LibraryPage) or nameof(PlaylistDetailPage) => NavLibrary,
                nameof(MashupPage) => NavMashup,
                nameof(ArtistStudioPage) => NavArtist,
                nameof(ProfilePage) => NavProfile,
                nameof(SettingsPage) => NavSettings,
                _ => null
            };
            if (active != null)
            {
                active.Background = UiFactory.Brush("#26F59E0B");
                active.Foreground = UiFactory.Brush("#FCD34D");
            }
        }

        private void UpdateAmbientGlowToggleVisual()
        {
            bool on = SessionState.AmbientGlowEnabled;
            BtnAmbientGlow.Background = on ? UiFactory.Brush("#26F59E0B") : new SolidColorBrush(Microsoft.UI.Colors.Transparent);
            AmbientGlowIcon.Foreground = on ? UiFactory.Brush("#F59E0B") : UiFactory.Brush("#71717A");
        }

        private async Task ApplyAmbientGlowAsync()
        {
            UpdateAmbientGlowToggleVisual();
            var song = App.Audio.CurrentSong;
            if (!SessionState.IsLoggedIn || !SessionState.AmbientGlowEnabled || song == null || string.IsNullOrWhiteSpace(song.ThumbnailUrl))
            {
                AmbientGlowHost.Visibility = Visibility.Collapsed;
                return;
            }

            var (primary, secondary) = await AmbientColorExtractor.ExtractAsync(song.ThumbnailUrl);
            if (!SessionState.AmbientGlowEnabled || App.Audio.CurrentSong?.Id != song.Id)
                return;

            GlowStopPrimary.Color = primary;
            GlowStopSecondary.Color = secondary;
            AmbientGlowHost.Visibility = Visibility.Visible;
        }

        public async Task PlaySongAndNotifyAsync(SongDto song, IEnumerable<SongDto>? queueContext = null)
        {
            if (song.IsLocked)
            {
                ShowToast("Bài hát độc quyền — Vui lòng nâng cấp gói Audiophile!", InfoBarSeverity.Warning);
                NavigateTo(typeof(ProfilePage));
                return;
            }
            App.Mashup.Stop();
            await App.Audio.PlaySongAsync(song, queueContext);
            UpdatePlayerBar();
            await ApplyAmbientGlowAsync();
        }

        public async Task ShowAddToPlaylistDialogAsync(SongDto song)
        {
            if (SessionState.Playlists.Count == 0)
            {
                ShowToast("Bạn chưa có playlist nào. Hãy tạo playlist trong Thư viện trước!", InfoBarSeverity.Warning);
                return;
            }

            var combo = new ComboBox
            {
                ItemsSource = SessionState.Playlists.Select(p => p.Name).ToList(),
                SelectedIndex = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            var dialog = new ContentDialog
            {
                Title = $"Thêm \"{song.Title}\" vào Playlist",
                Content = combo,
                PrimaryButtonText = "Thêm",
                CloseButtonText = "Hủy",
                XamlRoot = RootGrid.XamlRoot
            };

            if (await dialog.ShowAsync() == ContentDialogResult.Primary && combo.SelectedIndex >= 0)
            {
                var pl = SessionState.Playlists[combo.SelectedIndex];
                try
                {
                    await App.Api.AddSongToPlaylistAsync(pl.Id, song.Id);
                    SessionState.Playlists = await App.Api.GetPlaylistsAsync();
                    ShowToast($"Đã thêm vào playlist \"{pl.Name}\"", InfoBarSeverity.Success);
                }
                catch (Exception ex)
                {
                    ShowToast(ex.Message, InfoBarSeverity.Error);
                }
            }
        }

        private void UpdatePlayerBar()
        {
            var song = App.Audio.CurrentSong;
            if (song == null)
            {
                PlayerTitle.Text = "Chưa chọn bài hát";
                PlayerArtist.Text = "Cadenza Studio";
                PlayerModeTag.Text = "READY";
                PlayPauseIcon.Icon = "PlayFilled";
                return;
            }

            PlayerTitle.Text = song.Title;
            PlayerArtist.Text = song.ArtistName;
            PlayerModeTag.Text = App.Audio.IsStemMode
                ? $"STEM LIVE • {(int)(App.Audio.VocalMix * 100)}% VOCAL"
                : $"{SessionState.Profile?.MaxBitrate ?? 128} KBPS";

            PlayPauseIcon.Icon = App.Audio.IsPlaying ? "PauseFilled" : "PlayFilled";

            if (_lastCoverSongId != song.Id)
            {
                _lastCoverSongId = song.Id;
                if (Uri.TryCreate(song.ThumbnailUrl, UriKind.Absolute, out var uri))
                {
                    PlayerCoverBorder.Child = new Image { Source = new BitmapImage(uri), Stretch = Stretch.UniformToFill };
                }
                else
                {
                    PlayerCoverBorder.Child = new CadenzaIcon { Icon = "Disc", Size = 24, Foreground = UiFactory.Brush("#66F59E0B") };
                }
                _ = ApplyAmbientGlowAsync();
            }

            _updatingSeek = true;
            var total = Math.Max(1, App.Audio.TotalTime.TotalSeconds);
            var cur = Math.Clamp(App.Audio.CurrentTime.TotalSeconds, 0, total);
            PlayerSeekSlider.Maximum = total;
            PlayerSeekSlider.Value = cur;
            PlayerTimeCur.Text = UiFactory.FormatDuration(cur);
            PlayerTimeTot.Text = UiFactory.FormatDuration(total);
            _updatingSeek = false;
        }

        private void NavHome_Click(object sender, RoutedEventArgs e) => NavigateTo(typeof(HomePage));
        private void NavSearch_Click(object sender, RoutedEventArgs e) => NavigateTo(typeof(SearchPage), SearchBox.Text);
        private void NavLibrary_Click(object sender, RoutedEventArgs e) => NavigateTo(typeof(LibraryPage));
        private void NavMashup_Click(object sender, RoutedEventArgs e) => NavigateTo(typeof(MashupPage));
        private void NavArtist_Click(object sender, RoutedEventArgs e) => NavigateTo(typeof(ArtistStudioPage));
        private void NavProfile_Click(object sender, RoutedEventArgs e) => NavigateTo(typeof(ProfilePage));
        private void NavSettings_Click(object sender, RoutedEventArgs e) => NavigateTo(typeof(SettingsPage));
        private void ToggleNowPlaying_Click(object sender, RoutedEventArgs e) => ToggleNowPlaying();
        private void BtnAmbientGlow_Click(object sender, RoutedEventArgs e) => SessionState.ToggleAmbientGlow();

        private void SearchBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter)
            {
                NavigateTo(typeof(SearchPage), SearchBox.Text);
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            App.Audio.Stop();
            App.Mashup.Stop();
            SessionState.Clear();
            _lastCoverSongId = -1;
            ShowAuth();
        }

        private void BtnPlayPause_Click(object sender, RoutedEventArgs e) => App.Audio.TogglePlayPause();
        private async void BtnNext_Click(object sender, RoutedEventArgs e) => await App.Audio.NextAsync();
        private async void BtnPrev_Click(object sender, RoutedEventArgs e) => await App.Audio.PreviousAsync();

        private void BtnShuffle_Click(object sender, RoutedEventArgs e)
        {
            App.Audio.Shuffle = !App.Audio.Shuffle;
            ShuffleIcon.Foreground = App.Audio.Shuffle ? UiFactory.Brush("#F59E0B") : UiFactory.Brush("#A1A1AA");
        }

        private void BtnRepeat_Click(object sender, RoutedEventArgs e)
        {
            App.Audio.Repeat = App.Audio.Repeat switch
            {
                RepeatMode.Off => RepeatMode.All,
                RepeatMode.All => RepeatMode.One,
                _ => RepeatMode.Off
            };
            RepeatIcon.Icon = App.Audio.Repeat == RepeatMode.One ? "Repeat1" : "Repeat";
            RepeatIcon.Foreground = App.Audio.Repeat == RepeatMode.Off ? UiFactory.Brush("#A1A1AA") : UiFactory.Brush("#F59E0B");
        }

        private void BtnMute_Click(object sender, RoutedEventArgs e)
        {
            if (VolumeSlider.Value > 0)
            {
                _lastNonZeroVolume = VolumeSlider.Value;
                VolumeSlider.Value = 0;
            }
            else
            {
                VolumeSlider.Value = _lastNonZeroVolume > 0 ? _lastNonZeroVolume : 85;
            }
        }

        private void PlayerSeekSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            if (_updatingSeek || App.Audio.CurrentSong == null) return;
            if (Math.Abs(e.NewValue - App.Audio.CurrentTime.TotalSeconds) > 1.2)
            {
                App.Audio.Seek(TimeSpan.FromSeconds(e.NewValue));
            }
        }

        private void VolumeSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            App.Audio.SetVolume((float)(e.NewValue / 100.0));
            if (VolumeIcon != null)
            {
                VolumeIcon.Icon = e.NewValue <= 0.01 ? "VolumeX" : "Volume2";
            }
        }
    }
}
