using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RX_Client_WinUI.Services;

namespace RX_Client_WinUI.Views
{
    public sealed partial class LibraryPage : Page
    {
        public LibraryPage()
        {
            InitializeComponent();
            Loaded += async (_, _) => await ReloadAsync();
        }

        private async Task ReloadAsync()
        {
            try
            {
                SessionState.Playlists = await App.Api.GetPlaylistsAsync();
            }
            catch { }

            PlaylistsGrid.Items.Clear();
            foreach (var pl in SessionState.Playlists)
            {
                var panel = new StackPanel { Width = 196, Spacing = 8, Padding = new Thickness(12) };
                panel.Children.Add(UiFactory.CreateRoundedImage(pl.CoverUrl, 172, 12, "Disc"));
                panel.Children.Add(new TextBlock { Text = pl.Name, FontSize = 14, FontWeight = FontWeights.Bold, Foreground = UiFactory.Brush("#FFFFFF"), TextTrimming = TextTrimming.CharacterEllipsis });
                panel.Children.Add(UiFactory.IconLabel(pl.IsPublic ? "Globe" : "Lock", $"{pl.SongCount} bài hát • {(pl.IsPublic ? "Công khai" : "Riêng tư")}", 11, "#A1A1AA", 5));

                var btn = new Button
                {
                    Content = panel,
                    Background = UiFactory.Brush("#CC161621"),
                    BorderBrush = UiFactory.Brush("#22FFFFFF"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(16),
                    Padding = new Thickness(0),
                    Margin = new Thickness(0, 0, 14, 14)
                };
                int plId = pl.Id;
                btn.Click += (_, _) =>
                {
                    if (App.MainWindow is MainWindow mw) mw.NavigateTo(typeof(PlaylistDetailPage), plId);
                };
                PlaylistsGrid.Items.Add(btn);
            }
        }

        private async void CreatePlaylist_Click(object sender, RoutedEventArgs e)
        {
            var box = new TextBox { PlaceholderText = "Ví dụ: Đêm Nhạc Lossless" };
            var pub = new CheckBox { Content = "Hiển thị công khai", IsChecked = true };
            var content = new StackPanel { Spacing = 10 };
            content.Children.Add(box);
            content.Children.Add(pub);

            var dlg = new ContentDialog
            {
                Title = "Tạo Playlist mới",
                Content = content,
                PrimaryButtonText = "Tạo",
                CloseButtonText = "Hủy",
                XamlRoot = XamlRoot
            };

            if (await dlg.ShowAsync() == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(box.Text))
            {
                try
                {
                    await App.Api.CreatePlaylistAsync(box.Text.Trim(), pub.IsChecked == true);
                    await ReloadAsync();
                    if (App.MainWindow is MainWindow mw) mw.ShowToast("Đã tạo playlist mới!", InfoBarSeverity.Success);
                }
                catch (Exception ex)
                {
                    if (App.MainWindow is MainWindow mw) mw.ShowToast(ex.Message, InfoBarSeverity.Error);
                }
            }
        }
    }
}
