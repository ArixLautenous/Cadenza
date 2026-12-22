using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using RX_Client_WinUI.Services;
using Shared.DTOs;

namespace RX_Client_WinUI.Views
{
    public sealed partial class PlaylistDetailPage : Page
    {
        private int _playlistId;
        private PlaylistDetailDto? _detail;

        public PlaylistDetailPage()
        {
            InitializeComponent();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            if (e.Parameter is int id)
            {
                _playlistId = id;
                await LoadAsync();
            }
        }

        private async Task LoadAsync()
        {
            try
            {
                _detail = await App.Api.GetPlaylistAsync(_playlistId);
                TitleText.Text = _detail.Name;
                MetaText.Text = $"{(_detail.IsPublic ? "Công khai" : "Riêng tư")} • {_detail.Songs.Count} bài hát";
                if (!string.IsNullOrEmpty(_detail.CoverUrl))
                    CoverBorder.Child = UiFactory.LoadImage(_detail.CoverUrl, 136, 14);

                SongsPanel.Children.Clear();
                for (int i = 0; i < _detail.Songs.Count; i++)
                {
                    SongsPanel.Children.Add(UiFactory.CreateSongRow(
                        _detail.Songs[i], i,
                        async s => { if (App.MainWindow is MainWindow mw) await mw.PlaySongAndNotifyAsync(s, _detail.Songs); },
                        onRemove: async s =>
                        {
                            await App.Api.RemoveSongFromPlaylistAsync(_playlistId, s.Id);
                            await LoadAsync();
                        }));
                }
            }
            catch (Exception ex)
            {
                if (App.MainWindow is MainWindow mw) mw.ShowToast(ex.Message, InfoBarSeverity.Error);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            if (App.MainWindow is MainWindow mw) mw.NavigateTo(typeof(LibraryPage));
        }

        private async void PlayAll_Click(object sender, RoutedEventArgs e)
        {
            if (_detail?.Songs.Count > 0 && App.MainWindow is MainWindow mw)
                await mw.PlaySongAndNotifyAsync(_detail.Songs[0], _detail.Songs);
        }

        private async void AddSong_Click(object sender, RoutedEventArgs e)
        {
            if (_detail == null) return;
            var existing = _detail.Songs.Select(s => s.Id).ToHashSet();
            var candidates = SessionState.Songs.Where(s => !existing.Contains(s.Id)).ToList();
            if (candidates.Count == 0)
            {
                if (App.MainWindow is MainWindow mw) mw.ShowToast("Tất cả bài hát đã nằm trong playlist!", InfoBarSeverity.Informational);
                return;
            }

            var combo = new ComboBox
            {
                ItemsSource = candidates.Select(s => $"{s.Title} — {s.ArtistName}").ToList(),
                SelectedIndex = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            var dlg = new ContentDialog
            {
                Title = "Thêm bài hát vào Playlist",
                Content = combo,
                PrimaryButtonText = "Thêm",
                CloseButtonText = "Hủy",
                XamlRoot = XamlRoot
            };
            if (await dlg.ShowAsync() == ContentDialogResult.Primary && combo.SelectedIndex >= 0)
            {
                await App.Api.AddSongToPlaylistAsync(_playlistId, candidates[combo.SelectedIndex].Id);
                await LoadAsync();
            }
        }

        private async void DeletePlaylist_Click(object sender, RoutedEventArgs e)
        {
            await App.Api.DeletePlaylistAsync(_playlistId);
            if (App.MainWindow is MainWindow mw)
            {
                mw.ShowToast("Đã xóa playlist.", InfoBarSeverity.Informational);
                mw.NavigateTo(typeof(LibraryPage));
            }
        }
    }
}
