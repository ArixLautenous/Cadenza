using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RX_Client_WinUI.Services;

namespace RX_Client_WinUI.Views
{
    public sealed partial class ProfilePage : Page
    {
        public ProfilePage()
        {
            InitializeComponent();
            Loaded += (_, _) => Render();
        }

        private void Render()
        {
            var p = SessionState.Profile;
            if (p == null) return;

            UsernameText.Text = p.Username;
            VerifiedBadgeIcon.Visibility = p.IsVerified ? Visibility.Visible : Visibility.Collapsed;
            EmailText.Text = p.Email ?? "Chưa liên kết email";
            PlanSummaryText.Text = $"Gói hiện tại: {p.PlanName} ({p.MaxBitrate} kbps)" +
                (p.SubscriptionExpireDate.HasValue ? $" • Hết hạn {p.SubscriptionExpireDate:dd/MM/yyyy}" : " • Vĩnh viễn");
            BioText.Text = p.IsArtist ? p.Bio : string.Empty;

            if (!string.IsNullOrEmpty(p.ProfileImageUrl))
                AvatarBorder.Child = UiFactory.LoadImage(p.ProfileImageUrl, 104, 52);

            PlansGrid.Children.Clear();
            for (int i = 0; i < Math.Min(3, SessionState.Plans.Count); i++)
            {
                var plan = SessionState.Plans[i];
                bool isCurrent = p.PlanId == plan.Id;
                string accent = plan.Id >= 3 ? "#F59E0B" : (plan.Id == 2 ? "#10B981" : "#A1A1AA");

                var stack = new StackPanel { Spacing = 10 };
                var header = new Grid();
                header.Children.Add(new TextBlock { Text = plan.Name.ToUpperInvariant(), FontSize = 13, FontWeight = FontWeights.Bold, Foreground = UiFactory.Brush(accent), VerticalAlignment = VerticalAlignment.Center });
                if (plan.Id >= 2)
                {
                    header.Children.Add(new Controls.CadenzaIcon
                    {
                        Icon = plan.Id >= 3 ? "Crown" : "Sparkles",
                        Size = 18,
                        Foreground = UiFactory.Brush(accent),
                        HorizontalAlignment = HorizontalAlignment.Right
                    });
                }
                stack.Children.Add(header);
                stack.Children.Add(new TextBlock { Text = plan.Price <= 0 ? "Miễn phí" : $"{plan.Price:N0}đ/tháng", FontSize = 22, FontWeight = FontWeights.Bold, Foreground = UiFactory.Brush("#FFFFFF") });
                stack.Children.Add(new TextBlock { Text = plan.Description, FontSize = 12, TextWrapping = TextWrapping.Wrap, Foreground = UiFactory.Brush("#A1A1AA") });
                stack.Children.Add(UiFactory.IconLabel("Check", $"Bitrate tối đa: {plan.MaxBitrate} kbps", 12, "#10B981", 6));
                stack.Children.Add(UiFactory.IconLabel("Check", "Equalizer 10 băng tần & Mashup AI", 12, "#10B981", 6));
                stack.Children.Add(UiFactory.IconLabel("Check", plan.AllowExclusiveContent ? "Mở khóa bản Độc quyền Audiophile" : "Không bao gồm bản Độc quyền", 12, plan.AllowExclusiveContent ? "#F59E0B" : "#52525B", 6));

                var btn = new Button
                {
                    Content = isCurrent ? "Gói hiện tại (Gia hạn)" : $"Chọn gói {plan.Name}",
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Margin = new Thickness(0, 8, 0, 0),
                    CornerRadius = new CornerRadius(10),
                    Background = plan.Id >= 3 ? UiFactory.Brush("#F59E0B") : (plan.Id == 2 ? UiFactory.Brush("#10B981") : UiFactory.Brush("#22FFFFFF")),
                    Foreground = plan.Id >= 2 ? UiFactory.Brush("#09090B") : UiFactory.Brush("#FFFFFF"),
                    FontWeight = FontWeights.Bold,
                    BorderThickness = new Thickness(0)
                };
                int pid = plan.Id;
                string pname = plan.Name;
                btn.Click += async (_, _) => await UpgradeAsync(pid, pname);
                stack.Children.Add(btn);

                var card = new Border
                {
                    Background = plan.Id >= 3 ? UiFactory.Brush("#18F59E0B") : (plan.Id == 2 ? UiFactory.Brush("#1210B981") : UiFactory.Brush("#CC16161F")),
                    BorderBrush = UiFactory.Brush(plan.Id >= 3 ? "#66F59E0B" : (plan.Id == 2 ? "#5510B981" : "#22FFFFFF")),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(18),
                    Padding = new Thickness(20),
                    Child = stack
                };
                Grid.SetColumn(card, i);
                PlansGrid.Children.Add(card);
            }
        }

        private async Task UpgradeAsync(int planId, string planName)
        {
            var combo = new ComboBox
            {
                ItemsSource = new[] { "MoMo", "Visa", "MasterCard", "PayPal", "ZaloPay" },
                SelectedIndex = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            var dlg = new ContentDialog
            {
                Title = $"Nâng cấp gói {planName}",
                Content = combo,
                PrimaryButtonText = "Thanh toán mô phỏng",
                CloseButtonText = "Hủy",
                XamlRoot = XamlRoot
            };
            if (await dlg.ShowAsync() == ContentDialogResult.Primary)
            {
                try
                {
                    var method = combo.SelectedItem?.ToString() ?? "MoMo";
                    var res = await App.Api.UpgradePlanAsync(planId, method);
                    await App.Api.RefreshAllAsync();
                    Render();
                    if (App.MainWindow is MainWindow mw)
                    {
                        mw.RefreshHeaderAndSidebar();
                        mw.ShowToast(res.Message, InfoBarSeverity.Success);
                    }
                }
                catch (Exception ex)
                {
                    if (App.MainWindow is MainWindow mw) mw.ShowToast(ex.Message, InfoBarSeverity.Error);
                }
            }
        }

        private async void UploadAvatar_Click(object sender, RoutedEventArgs e)
        {
            var path = await WindowInteropHelper.PickFileAsync(".jpg", ".jpeg", ".png", ".webp");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                await App.Api.UploadAvatarAsync(path);
                await App.Api.RefreshAllAsync();
                Render();
                if (App.MainWindow is MainWindow mw) mw.ShowToast("Cập nhật ảnh đại diện thành công!", InfoBarSeverity.Success);
            }
            catch (Exception ex)
            {
                if (App.MainWindow is MainWindow mw) mw.ShowToast(ex.Message, InfoBarSeverity.Error);
            }
        }
    }
}
