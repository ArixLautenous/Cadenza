using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RX_Client_WinUI.Services;

namespace RX_Client_WinUI.Views
{
    public sealed partial class SettingsPage : Page
    {
        private readonly Slider[] _sliders = new Slider[10];
        private readonly TextBlock[] _labels = new TextBlock[10];
        private bool _updating;

        public SettingsPage()
        {
            InitializeComponent();
            Loaded += (_, _) =>
            {
                SessionState.AmbientGlowChanged += OnGlowChanged;
                InitUI();
            };
            Unloaded += (_, _) => SessionState.AmbientGlowChanged -= OnGlowChanged;
        }

        private void OnGlowChanged()
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                _updating = true;
                AmbientGlowSwitch.IsOn = SessionState.AmbientGlowEnabled;
                _updating = false;
            });
        }

        private void InitUI()
        {
            _updating = true;
            AmbientGlowSwitch.IsOn = SessionState.AmbientGlowEnabled;
            _updating = false;
            NewUsernameBox.Text = SessionState.Profile?.Username ?? "";
            NewEmailBox.Text = SessionState.Profile?.Email ?? "";

            PresetButtons.Children.Clear();
            foreach (var name in EqualizerSampleProvider.Presets.Keys)
            {
                var btn = new Button
                {
                    Content = name,
                    CornerRadius = new CornerRadius(14),
                    Padding = new Thickness(12, 6, 12, 6),
                    FontSize = 12,
                    Background = UiFactory.Brush("#14FFFFFF"),
                    Foreground = UiFactory.Brush("#E4E4E7"),
                    BorderThickness = new Thickness(0)
                };
                string presetName = name;
                btn.Click += (_, _) =>
                {
                    App.Audio.ApplyEqPreset(presetName);
                    SyncSliders();
                };
                PresetButtons.Children.Add(btn);
            }

            EqGrid.Children.Clear();
            EqGrid.ColumnDefinitions.Clear();
            for (int i = 0; i < 10; i++)
            {
                EqGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                int bandIdx = i;

                var valText = new TextBlock
                {
                    Text = FormatDb(App.Audio.EqGains[i]),
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = UiFactory.Brush("#FCD34D"),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                var slider = new Slider
                {
                    Orientation = Orientation.Vertical,
                    Height = 160,
                    Minimum = -15,
                    Maximum = 15,
                    Value = App.Audio.EqGains[i],
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                slider.ValueChanged += (_, e) =>
                {
                    if (_updating) return;
                    App.Audio.SetEqBand(bandIdx, (float)e.NewValue);
                    valText.Text = FormatDb((float)e.NewValue);
                };

                var freqText = new TextBlock
                {
                    Text = EqualizerSampleProvider.Labels[i],
                    FontSize = 11,
                    Foreground = UiFactory.Brush("#A1A1AA"),
                    HorizontalAlignment = HorizontalAlignment.Center
                };

                _sliders[i] = slider;
                _labels[i] = valText;

                var col = new StackPanel { Spacing = 8, HorizontalAlignment = HorizontalAlignment.Center };
                col.Children.Add(valText);
                col.Children.Add(slider);
                col.Children.Add(freqText);

                Grid.SetColumn(col, i);
                EqGrid.Children.Add(col);
            }
        }

        private void SyncSliders()
        {
            _updating = true;
            for (int i = 0; i < 10; i++)
            {
                if (_sliders[i] != null) _sliders[i].Value = App.Audio.EqGains[i];
                if (_labels[i] != null) _labels[i].Text = FormatDb(App.Audio.EqGains[i]);
            }
            _updating = false;
        }

        private void AmbientGlowSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            if (_updating) return;
            SessionState.SetAmbientGlow(AmbientGlowSwitch.IsOn);
        }

        private void ResetEq_Click(object sender, RoutedEventArgs e)
        {
            App.Audio.ApplyEqPreset("Mặc định");
            SyncSliders();
        }

        private static string FormatDb(float db) => db > 0 ? $"+{db:0}" : $"{db:0}";

        private async void SaveUsername_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var res = await App.Api.ChangeUsernameAsync(NewUsernameBox.Text.Trim());
                await App.Api.RefreshAllAsync();
                if (App.MainWindow is MainWindow mw) { mw.RefreshHeaderAndSidebar(); mw.ShowToast(res.Message, InfoBarSeverity.Success); }
            }
            catch (Exception ex) { if (App.MainWindow is MainWindow mw) mw.ShowToast(ex.Message, InfoBarSeverity.Error); }
        }

        private async void SaveEmail_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var res = await App.Api.UpdateEmailAsync(NewEmailBox.Text.Trim());
                await App.Api.RefreshAllAsync();
                if (App.MainWindow is MainWindow mw) mw.ShowToast(res.Message, InfoBarSeverity.Success);
            }
            catch (Exception ex) { if (App.MainWindow is MainWindow mw) mw.ShowToast(ex.Message, InfoBarSeverity.Error); }
        }

        private async void SavePassword_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var res = await App.Api.ChangePasswordAsync(OldPassBox.Password, NewPassBox.Password);
                OldPassBox.Password = "";
                NewPassBox.Password = "";
                if (App.MainWindow is MainWindow mw) mw.ShowToast(res.Message, InfoBarSeverity.Success);
            }
            catch (Exception ex) { if (App.MainWindow is MainWindow mw) mw.ShowToast(ex.Message, InfoBarSeverity.Error); }
        }
    }
}
