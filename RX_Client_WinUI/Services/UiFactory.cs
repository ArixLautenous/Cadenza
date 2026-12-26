using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using RX_Client_WinUI.Controls;
using Shared.DTOs;
using Windows.UI;

namespace RX_Client_WinUI.Services
{
    public static class UiFactory
    {
        public static SolidColorBrush Brush(string hex)
        {
            hex = hex.TrimStart('#');
            if (hex.Length == 6) hex = "FF" + hex;
            byte a = Convert.ToByte(hex[..2], 16);
            byte r = Convert.ToByte(hex[2..4], 16);
            byte g = Convert.ToByte(hex[4..6], 16);
            byte b = Convert.ToByte(hex[6..8], 16);
            return new SolidColorBrush(Color.FromArgb(a, r, g, b));
        }

        public static string FormatDuration(double seconds)
        {
            if (double.IsNaN(seconds) || seconds < 0) return "0:00";
            var ts = TimeSpan.FromSeconds(seconds);
            return $"{(int)ts.TotalMinutes}:{ts.Seconds:D2}";
        }

        public static string FormatNumber(int num)
        {
            if (num >= 1_000_000) return $"{num / 1_000_000.0:0.#}M";
            if (num >= 1_000) return $"{num / 1_000.0:0.#}K";
            return num.ToString();
        }

        public static StackPanel IconLabel(string iconName, string text, double iconSize = 15, string? iconColorHex = null, double spacing = 8)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = spacing, VerticalAlignment = VerticalAlignment.Center };
            var icon = new CadenzaIcon { Icon = iconName, Size = iconSize };
            if (!string.IsNullOrEmpty(iconColorHex)) icon.Foreground = Brush(iconColorHex);
            sp.Children.Add(icon);
            sp.Children.Add(new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center });
            return sp;
        }

        public static Image LoadImage(string? url, double size, double corner = 10)
        {
            var img = new Image
            {
                Width = size,
                Height = size,
                Stretch = Stretch.UniformToFill
            };
            if (!string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                var bmp = new BitmapImage(uri);
                bmp.ImageFailed += (_, _) =>
                {
                    var fb = SessionState.ToLocalFallbackAssetUrl(url);
                    if (!string.IsNullOrWhiteSpace(fb) && !string.Equals(fb, url, StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(fb, UriKind.Absolute, out var fbUri))
                    {
                        img.Source = new BitmapImage(fbUri);
                    }
                };
                img.Source = bmp;
            }
            return img;
        }

        public static UIElement CreatePlayerCoverElement(string? url)
        {
            if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
                return new CadenzaIcon { Icon = "Disc", Size = 24, Foreground = Brush("#66F59E0B") };

            var host = new Grid();
            var img = new Image { Stretch = Stretch.UniformToFill };
            var bmp = new BitmapImage(uri);
            bmp.ImageFailed += (_, _) =>
            {
                var fb = SessionState.ToLocalFallbackAssetUrl(url);
                if (!string.IsNullOrWhiteSpace(fb) && !string.Equals(fb, url, StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(fb, UriKind.Absolute, out var fbUri))
                {
                    var fbBmp = new BitmapImage(fbUri);
                    fbBmp.ImageFailed += (_, _) =>
                    {
                        host.Children.Clear();
                        host.Children.Add(new CadenzaIcon { Icon = "Disc", Size = 24, Foreground = Brush("#66F59E0B") });
                    };
                    img.Source = fbBmp;
                }
                else
                {
                    host.Children.Clear();
                    host.Children.Add(new CadenzaIcon { Icon = "Disc", Size = 24, Foreground = Brush("#66F59E0B") });
                }
            };
            img.Source = bmp;
            host.Children.Add(img);
            return host;
        }

        public static Border CreateRoundedImage(string? url, double size, double radius = 10, string fallbackIcon = "Disc")
        {
            var border = new Border
            {
                Width = size,
                Height = size,
                CornerRadius = new CornerRadius(radius),
                Background = Brush("#16161F"),
                BorderBrush = Brush("#1EFFFFFF"),
                BorderThickness = new Thickness(1)
            };

            CadenzaIcon MakeFallbackIcon() => new CadenzaIcon
            {
                Icon = fallbackIcon,
                Size = Math.Max(16, Math.Min(48, size * 0.42)),
                Foreground = Brush("#66F59E0B")
            };

            if (!string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                var img = new Image
                {
                    Width = size,
                    Height = size,
                    Stretch = Stretch.UniformToFill
                };
                var bmp = new BitmapImage(uri);
                bmp.ImageFailed += (_, _) =>
                {
                    var fb = SessionState.ToLocalFallbackAssetUrl(url);
                    if (!string.IsNullOrWhiteSpace(fb) && !string.Equals(fb, url, StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(fb, UriKind.Absolute, out var fbUri))
                    {
                        var fbBmp = new BitmapImage(fbUri);
                        fbBmp.ImageFailed += (_, _) => border.Child = MakeFallbackIcon();
                        img.Source = fbBmp;
                    }
                    else
                    {
                        border.Child = MakeFallbackIcon();
                    }
                };
                img.Source = bmp;
                border.Child = img;
            }
            else
            {
                border.Child = MakeFallbackIcon();
            }

            return border;
        }

        public static Border CreateBadge(string text, string bgHex, string fgHex, string borderHex, string? iconName = null)
        {
            var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
            if (!string.IsNullOrEmpty(iconName))
            {
                content.Children.Add(new CadenzaIcon
                {
                    Icon = iconName,
                    Size = 10,
                    StrokeWidth = 2.2,
                    Foreground = Brush(fgHex)
                });
            }
            content.Children.Add(new TextBlock
            {
                Text = text,
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brush(fgHex),
                VerticalAlignment = VerticalAlignment.Center
            });

            return new Border
            {
                Background = Brush(bgHex),
                BorderBrush = Brush(borderHex),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(7, 2, 7, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = content
            };
        }

        public static FrameworkElement CreateSongRow(
            SongDto song,
            int index,
            Action<SongDto> onPlay,
            Action<SongDto>? onAddToPlaylist = null,
            Action<SongDto>? onRemove = null,
            Action<SongDto>? onEdit = null)
        {
            bool isCurrent = App.Audio.CurrentSong?.Id == song.Id;

            var grid = new Grid
            {
                ColumnSpacing = 12,
                Padding = new Thickness(12, 8, 12, 8),
                VerticalAlignment = VerticalAlignment.Center
            };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(32) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(140) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            UIElement indexElement = song.IsLocked
                ? new CadenzaIcon { Icon = "Lock", Size = 14, Foreground = Brush("#F59E0B") }
                : new TextBlock
                {
                    Text = (index + 1).ToString(),
                    Foreground = isCurrent ? Brush("#F59E0B") : Brush("#A1A1AA"),
                    FontSize = 13,
                    FontWeight = isCurrent ? FontWeights.Bold : FontWeights.Normal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
            Grid.SetColumn((FrameworkElement)indexElement, 0);
            grid.Children.Add(indexElement);

            var cover = CreateRoundedImage(song.ThumbnailUrl, 44, 8, "Music");
            Grid.SetColumn(cover, 1);
            grid.Children.Add(cover);

            var titleStack = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
            var topLine = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            topLine.Children.Add(new TextBlock
            {
                Text = song.Title,
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = isCurrent ? Brush("#FCD34D") : Brush("#F4F4F5"),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            if (song.IsExclusive)
                topLine.Children.Add(CreateBadge("ĐỘC QUYỀN", "#29F59E0B", "#FCD34D", "#66F59E0B", "Crown"));
            if (song.HasStems)
                topLine.Children.Add(CreateBadge("KARAOKE AI", "#2938BDF8", "#7DD3FC", "#6638BDF8", "Mic"));

            titleStack.Children.Add(topLine);
            titleStack.Children.Add(new TextBlock
            {
                Text = string.IsNullOrEmpty(song.GenreName) ? song.ArtistName : $"{song.ArtistName} • {song.GenreName}",
                FontSize = 12,
                Foreground = Brush("#A1A1AA"),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            Grid.SetColumn(titleStack, 2);
            grid.Children.Add(titleStack);

            var albumText = new TextBlock
            {
                Text = song.AlbumName,
                FontSize = 12,
                Foreground = Brush("#71717A"),
                VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(albumText, 3);
            grid.Children.Add(albumText);

            var durText = new TextBlock
            {
                Text = FormatDuration(song.Duration),
                FontSize = 12,
                Foreground = Brush("#A1A1AA"),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetColumn(durText, 4);
            grid.Children.Add(durText);

            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
            var playBtn = new Button
            {
                Content = new CadenzaIcon { Icon = isCurrent && App.Audio.IsPlaying ? "PauseFilled" : "PlayFilled", Size = 12, Foreground = Brush("#FBBF24") },
                Padding = new Thickness(9, 7, 9, 7),
                CornerRadius = new CornerRadius(8),
                Background = Brush("#22F59E0B"),
                BorderThickness = new Thickness(0)
            };
            ToolTipService.SetToolTip(playBtn, isCurrent && App.Audio.IsPlaying ? "Tạm dừng" : "Phát");
            playBtn.Click += (_, _) => onPlay(song);
            actions.Children.Add(playBtn);

            if (onAddToPlaylist != null)
            {
                var addBtn = new Button
                {
                    Content = new CadenzaIcon { Icon = "Plus", Size = 13, Foreground = Brush("#D4D4D8") },
                    Padding = new Thickness(8, 7, 8, 7),
                    CornerRadius = new CornerRadius(8),
                    Background = Brush("#14FFFFFF"),
                    BorderThickness = new Thickness(0)
                };
                ToolTipService.SetToolTip(addBtn, "Thêm vào Playlist");
                addBtn.Click += (_, _) => onAddToPlaylist(song);
                actions.Children.Add(addBtn);
            }

            if (onEdit != null)
            {
                var editBtn = new Button
                {
                    Content = new CadenzaIcon { Icon = "Edit", Size = 13, Foreground = Brush("#FCD34D") },
                    Padding = new Thickness(8, 7, 8, 7),
                    CornerRadius = new CornerRadius(8),
                    Background = Brush("#18FFFFFF"),
                    BorderThickness = new Thickness(0)
                };
                ToolTipService.SetToolTip(editBtn, "Chỉnh sửa bài hát & Lời nhạc");
                editBtn.Click += (_, _) => onEdit(song);
                actions.Children.Add(editBtn);
            }

            if (onRemove != null)
            {
                var remBtn = new Button
                {
                    Content = new CadenzaIcon { Icon = "Trash", Size = 13, Foreground = Brush("#FDA4AF") },
                    Padding = new Thickness(8, 7, 8, 7),
                    CornerRadius = new CornerRadius(8),
                    Background = Brush("#22FB7185"),
                    BorderThickness = new Thickness(0)
                };
                ToolTipService.SetToolTip(remBtn, "Gỡ bài hát");
                remBtn.Click += (_, _) => onRemove(song);
                actions.Children.Add(remBtn);
            }

            Grid.SetColumn(actions, 5);
            grid.Children.Add(actions);

            return new Border
            {
                Background = isCurrent ? Brush("#1FF59E0B") : Brush("#08FFFFFF"),
                BorderBrush = isCurrent ? Brush("#55F59E0B") : Brush("#12FFFFFF"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(0, 0, 0, 6),
                Child = grid
            };
        }
    }
}
