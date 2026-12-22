using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RX_Client_WinUI.Services;
using Shared.Enums;

namespace RX_Client_WinUI.Views
{
    public sealed partial class AuthPage : Page
    {
        private readonly MainWindow _host;

        public AuthPage(MainWindow host)
        {
            InitializeComponent();
            _host = host;
            Loaded += async (_, _) => await CheckServerAsync();
        }

        private async Task CheckServerAsync()
        {
            ConnDot.Fill = UiFactory.Brush("#F59E0B");
            ConnText.Text = "Đang kiểm tra kết nối RX Server...";
            var health = await App.Api.CheckHealthAsync();
            if (health != null && health.Status == "ok")
            {
                ConnDot.Fill = UiFactory.Brush("#10B981");
                ConnBanner.Background = UiFactory.Brush("#1810B981");
                ConnBanner.BorderBrush = UiFactory.Brush("#4410B981");
                ConnText.Text = $"Đã kết nối • {health.Database} • {health.Songs} bài hát";
            }
            else
            {
                ConnDot.Fill = UiFactory.Brush("#FB7185");
                ConnBanner.Background = UiFactory.Brush("#18FB7185");
                ConnBanner.BorderBrush = UiFactory.Brush("#44FB7185");
                ConnText.Text = "Chưa kết nối được RX Server (cổng 5158)";
            }
        }

        private async void RetryHealth_Click(object sender, RoutedEventArgs e) => await CheckServerAsync();

        private void ShowMsg(string msg, InfoBarSeverity sev)
        {
            AuthStatus.Message = msg;
            AuthStatus.Severity = sev;
            AuthStatus.IsOpen = true;
        }

        private void SwitchTab(int idx)
        {
            LoginPanel.Visibility = idx == 0 ? Visibility.Visible : Visibility.Collapsed;
            RegisterPanel.Visibility = idx == 1 ? Visibility.Visible : Visibility.Collapsed;
            ForgotPanel.Visibility = idx == 2 ? Visibility.Visible : Visibility.Collapsed;
            AuthStatus.IsOpen = false;
        }

        private void TabLogin_Click(object sender, RoutedEventArgs e) => SwitchTab(0);
        private void TabRegister_Click(object sender, RoutedEventArgs e) => SwitchTab(1);
        private void TabForgot_Click(object sender, RoutedEventArgs e) => SwitchTab(2);

        private void FillDemo(string user)
        {
            SwitchTab(0);
            LoginUser.Text = user;
            LoginPass.Password = "12345678";
        }

        private void DemoArtist_Click(object sender, RoutedEventArgs e) => FillDemo("artist");
        private void DemoPro_Click(object sender, RoutedEventArgs e) => FillDemo("pro");
        private void DemoListener_Click(object sender, RoutedEventArgs e) => FillDemo("listener");

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            BtnLogin.IsEnabled = false;
            try
            {
                var res = await App.Api.LoginAsync(LoginUser.Text.Trim(), LoginPass.Password);
                SessionState.Token = res.Token;
                await _host.EnterShellAsync();
            }
            catch (Exception ex)
            {
                ShowMsg(ex.Message, InfoBarSeverity.Error);
            }
            finally
            {
                BtnLogin.IsEnabled = true;
            }
        }

        private async void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var tag = (RegRole.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "0";
                var role = (UserRole)int.Parse(tag);
                var res = await App.Api.RegisterAsync(RegUser.Text.Trim(), RegEmail.Text.Trim(), RegPass.Password, RegConfirm.Password, role);
                ShowMsg(res.Message, InfoBarSeverity.Success);
                SwitchTab(0);
            }
            catch (Exception ex)
            {
                ShowMsg(ex.Message, InfoBarSeverity.Error);
            }
        }

        private async void BtnForgot_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var res = await App.Api.ForgotPasswordAsync(ForgotEmail.Text.Trim());
                ShowMsg(res.Message, InfoBarSeverity.Success);
            }
            catch (Exception ex)
            {
                ShowMsg(ex.Message, InfoBarSeverity.Error);
            }
        }

        private async void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var res = await App.Api.ResetPasswordAsync(ForgotEmail.Text.Trim(), ResetCode.Text.Trim(), ResetNewPass.Password);
                ShowMsg(res.Message, InfoBarSeverity.Success);
                SwitchTab(0);
            }
            catch (Exception ex)
            {
                ShowMsg(ex.Message, InfoBarSeverity.Error);
            }
        }
    }
}
