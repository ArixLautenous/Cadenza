using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using RX_Client_WinUI.Services;
using Shared.DTOs;
using Windows.System;

namespace RX_Client_WinUI.Views
{
    public sealed partial class SearchPage : Page
    {
        public SearchPage()
        {
            InitializeComponent();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            if (e.Parameter is string q && !string.IsNullOrWhiteSpace(q))
            {
                QueryBox.Text = q;
                await ExecuteSearchAsync(q);
            }
            else
            {
                RenderSongs(SessionState.Songs);
            }
        }

        private async Task ExecuteSearchAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                SubtitleText.Text = $"Hiển thị toàn bộ {SessionState.Songs.Count} bài hát";
                RenderSongs(SessionState.Songs);
                return;
            }

            try
            {
                var found = await App.Api.SearchSongsAsync(query.Trim());
                SubtitleText.Text = $"Tìm thấy {found.Count} kết quả cho \"{query.Trim()}\"";
                RenderSongs(found);
            }
            catch (Exception ex)
            {
                SubtitleText.Text = ex.Message;
            }
        }

        private void RenderSongs(List<SongDto> songs)
        {
            ResultsPanel.Children.Clear();
            if (songs.Count == 0)
            {
                var empty = new StackPanel { Spacing = 10, Margin = new Thickness(12, 32, 12, 32), HorizontalAlignment = HorizontalAlignment.Center };
                empty.Children.Add(new RX_Client_WinUI.Controls.CadenzaIcon { Icon = "Search", Size = 36, Foreground = UiFactory.Brush("#52525B") });
                empty.Children.Add(new TextBlock
                {
                    Text = "Không tìm thấy bài hát phù hợp.",
                    Foreground = UiFactory.Brush("#71717A"),
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                ResultsPanel.Children.Add(empty);
                return;
            }
            for (int i = 0; i < songs.Count; i++)
            {
                ResultsPanel.Children.Add(UiFactory.CreateSongRow(
                    songs[i], i,
                    async s => { if (App.MainWindow is MainWindow mw) await mw.PlaySongAndNotifyAsync(s, songs); },
                    async s => { if (App.MainWindow is MainWindow mw) await mw.ShowAddToPlaylistDialogAsync(s); }));
            }
        }

        private async void SearchBtn_Click(object sender, RoutedEventArgs e) => await ExecuteSearchAsync(QueryBox.Text);
        private async void QueryBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == VirtualKey.Enter) await ExecuteSearchAsync(QueryBox.Text);
        }
    }
}
