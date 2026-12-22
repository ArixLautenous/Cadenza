using Microsoft.UI.Xaml;
using RX_Client_WinUI.Services;

namespace RX_Client_WinUI
{
    public partial class App : Application
    {
        public static Window? MainWindow { get; private set; }
        public static ApiClient Api { get; } = new();
        public static CadenzaAudioEngine Audio { get; } = new();
        public static MashupAudioService Mashup { get; } = new();

        public App()
        {
            InitializeComponent();
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            MainWindow = new MainWindow();
            Audio.AttachDispatcher(MainWindow.DispatcherQueue);
            MainWindow.Activate();
        }
    }
}
