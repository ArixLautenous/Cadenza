using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RX_Client_WinUI.Services;

namespace RX_Client_WinUI.Views
{
    public sealed partial class ArtistStudioPage : Page
    {
        private string? _audioPath;
        private string? _coverPath;
        private string? _albumCoverPath;

        public ArtistStudioPage()
        {
            InitializeComponent();
            Loaded += (_, _) => Render();
        }

        private void Render()
        {
            var prof = SessionState.Profile;
            if (prof == null) return;

            StatsText.Text = "Quản lý sản phẩm âm nhạc, album, lời bài hát (.lrc) và hồ sơ nghệ sĩ của bạn.";
            StatFollowers.Text = UiFactory.FormatNumber(prof.FollowersCount);
            StatListens.Text = UiFactory.FormatNumber(prof.TotalListens);
            StatSongs.Text = prof.UploadedSongs.Count.ToString();
            StatAlbums.Text = prof.Albums.Count.ToString();
            BioBox.Text = prof.Bio;

            UploadGenre.ItemsSource = SessionState.Genres.Select(g => g.Name).ToList();
            if (SessionState.Genres.Count > 0) UploadGenre.SelectedIndex = 0;

            var albumNames = new List<string> { "Đĩa đơn (Single)" };
            albumNames.AddRange(prof.Albums.Select(a => a.Title));
            UploadAlbum.ItemsSource = albumNames;
            UploadAlbum.SelectedIndex = 0;

            MySongsPanel.Children.Clear();
            for (int i = 0; i < prof.UploadedSongs.Count; i++)
            {
                var song = prof.UploadedSongs[i];
                MySongsPanel.Children.Add(UiFactory.CreateSongRow(
                    song, i,
                    async s => { if (App.MainWindow is MainWindow mw) await mw.PlaySongAndNotifyAsync(s, prof.UploadedSongs); },
                    onRemove: async s =>
                    {
                        await App.Api.DeleteSongAsync(s.Id);
                        await App.Api.RefreshAllAsync();
                        Render();
                        if (App.MainWindow is MainWindow mw) mw.ShowToast("Đã xóa bài hát.", InfoBarSeverity.Informational);
                    },
                    onEdit: async s => await ShowEditSongDialogAsync(s)));
            }
        }

        private async Task ShowEditSongDialogAsync(Shared.DTOs.SongDto song)
        {
            var prof = SessionState.Profile;
            if (prof == null) return;

            var titleBox = new TextBox { Header = "Tên bài hát", Text = song.Title };
            var genreBox = new ComboBox
            {
                Header = "Thể loại",
                ItemsSource = SessionState.Genres.Select(g => g.Name).ToList(),
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            int gIdx = SessionState.Genres.FindIndex(g => g.Id == song.GenreId);
            genreBox.SelectedIndex = gIdx >= 0 ? gIdx : 0;

            var albumNames = new List<string> { "Đĩa đơn (Single)" };
            albumNames.AddRange(prof.Albums.Select(a => a.Title));
            var albumBox = new ComboBox
            {
                Header = "Album",
                ItemsSource = albumNames,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            int aIdx = song.AlbumId.HasValue ? prof.Albums.FindIndex(a => a.Id == song.AlbumId.Value) : -1;
            albumBox.SelectedIndex = aIdx >= 0 ? aIdx + 1 : 0;

            var exclusiveCheck = new CheckBox { Content = "Nội dung độc quyền Audiophile", IsChecked = song.IsExclusive };
            var lyricsBox = new TextBox
            {
                Header = "Lời bài hát (.lrc hoặc text thường)",
                Text = song.Lyrics ?? string.Empty,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                Height = 140
            };

            var stack = new StackPanel { Spacing = 10, MinWidth = 420 };
            stack.Children.Add(titleBox);
            stack.Children.Add(genreBox);
            stack.Children.Add(albumBox);
            stack.Children.Add(exclusiveCheck);
            stack.Children.Add(lyricsBox);

            var dlg = new ContentDialog
            {
                Title = $"Chỉnh sửa: {song.Title}",
                Content = stack,
                PrimaryButtonText = "Lưu thay đổi",
                CloseButtonText = "Hủy",
                XamlRoot = XamlRoot
            };

            if (await dlg.ShowAsync() == ContentDialogResult.Primary)
            {
                try
                {
                    int newGenreId = genreBox.SelectedIndex >= 0 ? SessionState.Genres[genreBox.SelectedIndex].Id : song.GenreId;
                    int? newAlbumId = albumBox.SelectedIndex > 0 ? prof.Albums[albumBox.SelectedIndex - 1].Id : null;
                    await App.Api.UpdateSongAsync(song.Id, titleBox.Text.Trim(), newGenreId, newAlbumId, exclusiveCheck.IsChecked == true, lyricsBox.Text);
                    await App.Api.RefreshAllAsync();
                    Render();
                    if (App.MainWindow is MainWindow mw) mw.ShowToast("Đã lưu chỉnh sửa bài hát!", InfoBarSeverity.Success);
                }
                catch (Exception ex)
                {
                    if (App.MainWindow is MainWindow mw) mw.ShowToast(ex.Message, InfoBarSeverity.Error);
                }
            }
        }

        private async void PickAudio_Click(object sender, RoutedEventArgs e)
        {
            _audioPath = await WindowInteropHelper.PickFileAsync(".mp3", ".flac", ".wav", ".m4a", ".ogg", ".opus");
            AudioPathText.Text = _audioPath != null ? Path.GetFileName(_audioPath) : "Chưa chọn file nhạc";
        }

        private async void PickCover_Click(object sender, RoutedEventArgs e)
        {
            _coverPath = await WindowInteropHelper.PickFileAsync(".jpg", ".jpeg", ".png", ".webp");
            CoverPathText.Text = _coverPath != null ? Path.GetFileName(_coverPath) : "Chưa chọn ảnh bìa";
        }

        private async void PickAlbumCover_Click(object sender, RoutedEventArgs e)
        {
            _albumCoverPath = await WindowInteropHelper.PickFileAsync(".jpg", ".jpeg", ".png", ".webp");
            AlbumCoverText.Text = _albumCoverPath != null ? Path.GetFileName(_albumCoverPath) : "Tùy chọn";
        }

        private async void BtnUpload_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UploadTitle.Text) || string.IsNullOrEmpty(_audioPath))
            {
                if (App.MainWindow is MainWindow mw) mw.ShowToast("Vui lòng nhập tên bài hát và chọn file nhạc!", InfoBarSeverity.Warning);
                return;
            }

            BtnUpload.IsEnabled = false;
            try
            {
                int genreId = UploadGenre.SelectedIndex >= 0 ? SessionState.Genres[UploadGenre.SelectedIndex].Id : 1;
                int? albumId = UploadAlbum.SelectedIndex > 0 && SessionState.Profile != null
                    ? SessionState.Profile.Albums[UploadAlbum.SelectedIndex - 1].Id
                    : null;

                await App.Api.UploadSongAsync(UploadTitle.Text.Trim(), genreId, albumId, UploadExclusive.IsChecked == true, UploadLyrics.Text, _audioPath, _coverPath);
                await App.Api.RefreshAllAsync();
                UploadTitle.Text = "";
                UploadLyrics.Text = "";
                _audioPath = null;
                _coverPath = null;
                AudioPathText.Text = "Chưa chọn file nhạc";
                CoverPathText.Text = "Chưa chọn ảnh bìa";
                Render();
                if (App.MainWindow is MainWindow mw) mw.ShowToast("Phát hành bài hát thành công!", InfoBarSeverity.Success);
            }
            catch (Exception ex)
            {
                if (App.MainWindow is MainWindow mw) mw.ShowToast(ex.Message, InfoBarSeverity.Error);
            }
            finally
            {
                BtnUpload.IsEnabled = true;
            }
        }

        private async void BtnCreateAlbum_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NewAlbumTitle.Text)) return;
            try
            {
                await App.Api.CreateAlbumAsync(NewAlbumTitle.Text.Trim(), _albumCoverPath);
                await App.Api.RefreshAllAsync();
                NewAlbumTitle.Text = "";
                _albumCoverPath = null;
                AlbumCoverText.Text = "Tùy chọn";
                Render();
                if (App.MainWindow is MainWindow mw) mw.ShowToast("Đã tạo Album mới!", InfoBarSeverity.Success);
            }
            catch (Exception ex)
            {
                if (App.MainWindow is MainWindow mw) mw.ShowToast(ex.Message, InfoBarSeverity.Error);
            }
        }

        private async void BtnSaveBio_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await App.Api.UpdateBioAsync(BioBox.Text);
                await App.Api.RefreshAllAsync();
                if (App.MainWindow is MainWindow mw) mw.ShowToast("Đã lưu tiểu sử nghệ sĩ!", InfoBarSeverity.Success);
            }
            catch (Exception ex)
            {
                if (App.MainWindow is MainWindow mw) mw.ShowToast(ex.Message, InfoBarSeverity.Error);
            }
        }
    }
}
