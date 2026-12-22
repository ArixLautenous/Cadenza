using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace RX_Client_WinUI.Controls
{
    /// <summary>
    /// Resolution-independent Lucide-style vector icon control (24x24 Canvas inside Viewbox).
    /// Zero dependency on system icon fonts; automatically inherits Foreground brush.
    /// </summary>
    public sealed class CadenzaIcon : UserControl
    {
        public static readonly DependencyProperty IconProperty =
            DependencyProperty.Register(nameof(Icon), typeof(string), typeof(CadenzaIcon),
                new PropertyMetadata("Music", OnVisualPropertyChanged));

        public static readonly DependencyProperty SizeProperty =
            DependencyProperty.Register(nameof(Size), typeof(double), typeof(CadenzaIcon),
                new PropertyMetadata(16.0, OnVisualPropertyChanged));

        public static readonly DependencyProperty StrokeWidthProperty =
            DependencyProperty.Register(nameof(StrokeWidth), typeof(double), typeof(CadenzaIcon),
                new PropertyMetadata(2.0, OnVisualPropertyChanged));

        public string Icon
        {
            get => (string)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        public double Size
        {
            get => (double)GetValue(SizeProperty);
            set => SetValue(SizeProperty, value);
        }

        public double StrokeWidth
        {
            get => (double)GetValue(StrokeWidthProperty);
            set => SetValue(StrokeWidthProperty, value);
        }

        private readonly Viewbox _viewbox;
        private Canvas? _canvas;
        private long _fgCallbackToken;

        private sealed record IconSpec(bool Filled, string[] Paths);

        private static readonly Dictionary<string, IconSpec> Icons = new(StringComparer.OrdinalIgnoreCase)
        {
            // Brand & Navigation
            ["Headphones"] = new(false, new[]
            {
                "M3 14h3a2 2 0 0 1 2 2v3a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-7a9 9 0 0 1 18 0v7a2 2 0 0 1-2 2h-1a2 2 0 0 1-2-2v-3a2 2 0 0 1 2-2h3"
            }),
            ["Home"] = new(false, new[]
            {
                "M15 21v-8a1 1 0 0 0-1-1h-4a1 1 0 0 0-1 1v8",
                "M3 10a2 2 0 0 1 .709-1.528l7-5.999a2 2 0 0 1 2.582 0l7 5.999A2 2 0 0 1 21 10v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"
            }),
            ["Search"] = new(false, new[]
            {
                "M11 3a8 8 0 1 0 0 16a8 8 0 1 0 0-16z",
                "M21 21l-4.3-4.3"
            }),
            ["Library"] = new(false, new[]
            {
                "M16 6l4 14",
                "M12 6v14",
                "M8 8v12",
                "M4 4v16"
            }),
            ["Mic"] = new(false, new[]
            {
                "M12 2a3 3 0 0 0-3 3v7a3 3 0 0 0 6 0V5a3 3 0 0 0-3-3z",
                "M19 10v2a7 7 0 0 1-14 0v-2",
                "M12 19v3"
            }),
            ["Sliders"] = new(false, new[]
            {
                "M21 4h-7",
                "M10 4H3",
                "M21 12h-9",
                "M8 12H3",
                "M21 20h-5",
                "M12 20H3",
                "M14 2v4",
                "M8 10v4",
                "M16 18v4"
            }),
            ["Sparkles"] = new(false, new[]
            {
                "M9.937 15.5A2 2 0 0 0 8.5 14.063l-6.135-1.582a.5.5 0 0 1 0-.962L8.5 9.936A2 2 0 0 0 9.937 8.5l1.582-6.135a.5.5 0 0 1 .963 0L14.063 8.5A2 2 0 0 0 15.5 9.937l6.135 1.581a.5.5 0 0 1 0 .964L15.5 14.063a2 2 0 0 0-1.437 1.437l-1.582 6.135a.5.5 0 0 1-.963 0z",
                "M20 3v4",
                "M22 5h-4",
                "M4 17v2",
                "M5 18H3"
            }),
            ["User"] = new(false, new[]
            {
                "M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2",
                "M12 3a4 4 0 1 0 0 8a4 4 0 1 0 0-8z"
            }),
            ["Settings"] = new(false, new[]
            {
                "M12 9a3 3 0 1 0 0 6a3 3 0 1 0 0-6z",
                "M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-4 0v-.09a1.65 1.65 0 0 0-1-1.51 1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1 0-4h.09a1.65 1.65 0 0 0 1.51-1 1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33h.01a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82v.01a1.65 1.65 0 0 0 1.51 1H21a2 2 0 0 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"
            }),
            ["LogOut"] = new(false, new[]
            {
                "M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4",
                "M16 17l5-5-5-5",
                "M21 12H9"
            }),
            ["ChevronDown"] = new(false, new[]
            {
                "M6 9l6 6 6-6"
            }),
            ["ArrowLeft"] = new(false, new[]
            {
                "M12 19l-7-7 7-7",
                "M19 12H5"
            }),

            // Transport (filled & outline)
            ["PlayFilled"] = new(true, new[]
            {
                "M6 4l14 8-14 8V4z"
            }),
            ["PauseFilled"] = new(true, new[]
            {
                "M6 4h4v16H6z",
                "M14 4h4v16h-4z"
            }),
            ["SkipBackFilled"] = new(true, new[]
            {
                "M19 20L9 12l10-8v16z",
                "M5 4h2v16H5z"
            }),
            ["SkipForwardFilled"] = new(true, new[]
            {
                "M5 4l10 8-10 8V4z",
                "M17 4h2v16h-2z"
            }),
            ["SquareFilled"] = new(true, new[]
            {
                "M5 5h14v14H5z"
            }),
            ["Play"] = new(false, new[]
            {
                "M6 4l14 8-14 8V4z"
            }),
            ["Pause"] = new(false, new[]
            {
                "M6 4h4v16H6z",
                "M14 4h4v16h-4z"
            }),
            ["Shuffle"] = new(false, new[]
            {
                "M2 18h1.4c1.3 0 2.5-.6 3.3-1.7l6.1-8.6c.7-1.1 2-1.7 3.3-1.7H22",
                "M18 2l4 4-4 4",
                "M2 6h1.9c1.5 0 2.9.9 3.6 2.2",
                "M22 18h-5.9c-1.3 0-2.6-.7-3.3-1.8l-.5-.8",
                "M18 14l4 4-4 4"
            }),
            ["Repeat"] = new(false, new[]
            {
                "M17 2l4 4-4 4",
                "M3 11v-1a4 4 0 0 1 4-4h14",
                "M7 22l-4-4 4-4",
                "M21 13v1a4 4 0 0 1-4 4H3"
            }),
            ["Repeat1"] = new(false, new[]
            {
                "M17 2l4 4-4 4",
                "M3 11v-1a4 4 0 0 1 4-4h14",
                "M7 22l-4-4 4-4",
                "M21 13v1a4 4 0 0 1-4 4H3",
                "M11 10h1v4"
            }),
            ["Volume2"] = new(false, new[]
            {
                "M11 4.702a.705.705 0 0 0-1.203-.498L6.413 7.587A1.4 1.4 0 0 1 5.416 8H3a1 1 0 0 0-1 1v6a1 1 0 0 0 1 1h2.416a1.4 1.4 0 0 1 .997.413l3.383 3.384A.705.705 0 0 0 11 19.298z",
                "M16 9a5 5 0 0 1 0 6",
                "M19.364 18.364a9 9 0 0 0 0-12.728"
            }),
            ["VolumeX"] = new(false, new[]
            {
                "M11 4.702a.705.705 0 0 0-1.203-.498L6.413 7.587A1.4 1.4 0 0 1 5.416 8H3a1 1 0 0 0-1 1v6a1 1 0 0 0 1 1h2.416a1.4 1.4 0 0 1 .997.413l3.383 3.384A.705.705 0 0 0 11 19.298z",
                "M22 9l-6 6",
                "M16 9l6 6"
            }),

            // Badges & Actions
            ["Crown"] = new(false, new[]
            {
                "M11.562 3.266a.5.5 0 0 1 .876 0L15.39 8.87a1 1 0 0 0 1.516.294L21.183 5.5a.5.5 0 0 1 .798.519l-2.834 10.246a1 1 0 0 1-.956.734H5.81a1 1 0 0 1-.957-.734L2.02 6.02a.5.5 0 0 1 .798-.519l4.276 3.664a1 1 0 0 0 1.516-.294z",
                "M5 21h14"
            }),
            ["Lock"] = new(false, new[]
            {
                "M5 11h14a2 2 0 0 1 2 2v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-7a2 2 0 0 1 2-2z",
                "M7 11V7a5 5 0 0 1 10 0v4"
            }),
            ["Globe"] = new(false, new[]
            {
                "M12 2a10 10 0 1 0 0 20a10 10 0 1 0 0-20z",
                "M12 2a14.5 14.5 0 0 0 0 20 14.5 14.5 0 0 0 0-20",
                "M2 12h20"
            }),
            ["Disc"] = new(false, new[]
            {
                "M12 2a10 10 0 1 0 0 20a10 10 0 1 0 0-20z",
                "M6 12c0-1.7.7-3.2 1.8-4.2",
                "M12 10a2 2 0 1 0 0 4a2 2 0 1 0 0-4z",
                "M18 12c0 1.7-.7 3.2-1.8 4.2"
            }),
            ["Plus"] = new(false, new[]
            {
                "M5 12h14",
                "M12 5v14"
            }),
            ["Trash"] = new(false, new[]
            {
                "M3 6h18",
                "M19 6v14c0 1-1 2-2 2H7c-1 0-2-1-2-2V6",
                "M8 6V4c0-1 1-2 2-2h4c1 0 2 1 2 2v2",
                "M10 11v6",
                "M14 11v6"
            }),
            ["Edit"] = new(false, new[]
            {
                "M12 20h9",
                "M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4Z"
            }),
            ["Upload"] = new(false, new[]
            {
                "M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4",
                "M17 8l-5-5-5 5",
                "M12 3v12"
            }),
            ["Music"] = new(false, new[]
            {
                "M9 18V5l12-2v13",
                "M6 15a3 3 0 1 0 0 6a3 3 0 1 0 0-6z",
                "M18 13a3 3 0 1 0 0 6a3 3 0 1 0 0-6z"
            }),
            ["ImagePlus"] = new(false, new[]
            {
                "M16 5h6",
                "M19 2v6",
                "M21 11.5V19a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h7.5",
                "M21 15l-3.086-3.086a2 2 0 0 0-2.828 0L6 21",
                "M9 7a2 2 0 1 0 0 4a2 2 0 1 0 0-4z"
            }),
            ["Save"] = new(false, new[]
            {
                "M15.2 3a2 2 0 0 1 1.4.6l3.8 3.8a2 2 0 0 1 .6 1.4V19a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2z",
                "M17 21v-7a1 1 0 0 0-1-1H8a1 1 0 0 0-1 1v7",
                "M7 3v4a1 1 0 0 0 1 1h7"
            }),
            ["Users"] = new(false, new[]
            {
                "M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2",
                "M9 3a4 4 0 1 0 0 8a4 4 0 1 0 0-8z",
                "M22 21v-2a4 4 0 0 0-3-3.87",
                "M16 3.13a4 4 0 0 1 0 7.75"
            }),
            ["BadgeCheck"] = new(false, new[]
            {
                "M3.85 8.62a4 4 0 0 1 4.78-4.77 4 4 0 0 1 6.74 0 4 4 0 0 1 4.78 4.78 4 4 0 0 1 0 6.74 4 4 0 0 1-4.77 4.78 4 4 0 0 1-6.75 0 4 4 0 0 1-4.78-4.77 4 4 0 0 1 0-6.76z",
                "M9 12l2 2 4-4"
            }),
            ["Camera"] = new(false, new[]
            {
                "M14.5 4h-5L7 7H4a2 2 0 0 0-2 2v9a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2V9a2 2 0 0 0-2-2h-3l-2.5-3z",
                "M12 10a3 3 0 1 0 0 6a3 3 0 1 0 0-6z"
            }),
            ["Check"] = new(false, new[]
            {
                "M20 6L9 17l-5-5"
            }),
            ["RotateCcw"] = new(false, new[]
            {
                "M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8",
                "M3 3v5h5"
            }),
            ["UserCog"] = new(false, new[]
            {
                "M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2",
                "M9 3a4 4 0 1 0 0 8a4 4 0 1 0 0-8z",
                "M18 11a3 3 0 1 0 0 6a3 3 0 1 0 0-6z"
            }),
            ["Mail"] = new(false, new[]
            {
                "M4 4h16a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z",
                "M22 7l-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7"
            }),
            ["KeyRound"] = new(false, new[]
            {
                "M2.586 17.414A2 2 0 0 0 2 18.828V21a1 1 0 0 0 1 1h3a1 1 0 0 0 1-1v-1a1 1 0 0 1 1-1h1a1 1 0 0 0 1-1v-1a1 1 0 0 1 1-1h.172a2 2 0 0 0 1.414-.586l.814-.814a6.5 6.5 0 1 0-4-4z",
                "M16.5 7a.5.5 0 1 0 0 1a.5.5 0 1 0 0-1z"
            }),
            ["ListMusic"] = new(false, new[]
            {
                "M21 15V6",
                "M18.5 15a2.5 2.5 0 1 0 0 5a2.5 2.5 0 1 0 0-5z",
                "M12 12H3",
                "M16 6H3",
                "M12 18H3"
            }),
            ["Info"] = new(false, new[]
            {
                "M12 2a10 10 0 1 0 0 20a10 10 0 1 0 0-20z",
                "M12 16v-4",
                "M12 8h.01"
            }),
            ["RefreshCw"] = new(false, new[]
            {
                "M3 12a9 9 0 0 1 9-9 9.75 9.75 0 0 1 6.74 2.74L21 8",
                "M21 3v5h-5",
                "M21 12a9 9 0 0 1-9 9 9.75 9.75 0 0 1-6.74-2.74L3 16",
                "M8 16H3v5"
            })
        };

        public CadenzaIcon()
        {
            IsHitTestVisible = false;
            IsTabStop = false;
            VerticalAlignment = VerticalAlignment.Center;
            HorizontalAlignment = HorizontalAlignment.Center;

            _viewbox = new Viewbox
            {
                Width = Size,
                Height = Size,
                Stretch = Stretch.Uniform
            };
            Content = _viewbox;

            _fgCallbackToken = RegisterPropertyChangedCallback(ForegroundProperty, (_, _) => ApplyBrush());
            Loaded += (_, _) =>
            {
                if (_fgCallbackToken == 0)
                {
                    _fgCallbackToken = RegisterPropertyChangedCallback(ForegroundProperty, (_, _) => ApplyBrush());
                }
                Rebuild();
                ApplyBrush();
            };
            Unloaded += (_, _) =>
            {
                if (_fgCallbackToken != 0)
                {
                    UnregisterPropertyChangedCallback(ForegroundProperty, _fgCallbackToken);
                    _fgCallbackToken = 0;
                }
            };
            Rebuild();
        }

        private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CadenzaIcon icon)
            {
                icon._viewbox.Width = icon.Size;
                icon._viewbox.Height = icon.Size;
                icon.Rebuild();
                icon.ApplyBrush();
            }
        }

        private void Rebuild()
        {
            if (!Icons.TryGetValue(Icon ?? "Music", out var spec))
                spec = Icons["Music"];

            var canvas = new Canvas { Width = 24, Height = 24 };
            foreach (var d in spec.Paths)
            {
                try
                {
                    var xaml = $"<Path xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" Data=\"{d}\" />";
                    var path = (Microsoft.UI.Xaml.Shapes.Path)XamlReader.Load(xaml);
                    if (spec.Filled)
                    {
                        path.StrokeThickness = 0;
                    }
                    else
                    {
                        path.StrokeThickness = StrokeWidth;
                        path.StrokeStartLineCap = PenLineCap.Round;
                        path.StrokeEndLineCap = PenLineCap.Round;
                        path.StrokeLineJoin = PenLineJoin.Round;
                    }
                    canvas.Children.Add(path);
                }
                catch
                {
                    // Guard against malformed path data
                }
            }

            _canvas = canvas;
            _viewbox.Child = canvas;
            ApplyBrush();
        }

        private void ApplyBrush()
        {
            if (_canvas == null) return;
            var brush = Foreground ?? new SolidColorBrush(Microsoft.UI.Colors.White);
            bool filled = Icons.TryGetValue(Icon ?? "Music", out var spec) && spec.Filled;

            foreach (var child in _canvas.Children)
            {
                if (child is Microsoft.UI.Xaml.Shapes.Path p)
                {
                    if (filled)
                    {
                        p.Fill = brush;
                        p.Stroke = null;
                    }
                    else
                    {
                        p.Stroke = brush;
                        p.Fill = null;
                    }
                }
            }
        }
    }
}
