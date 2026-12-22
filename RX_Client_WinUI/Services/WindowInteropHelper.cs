using Windows.Storage.Pickers;
using WinRT.Interop;

namespace RX_Client_WinUI.Services
{
    public static class WindowInteropHelper
    {
        public static async Task<string?> PickFileAsync(params string[] extensions)
        {
            var picker = new FileOpenPicker();
            foreach (var ext in extensions)
            {
                picker.FileTypeFilter.Add(ext.StartsWith('.') ? ext : $".{ext}");
            }

            if (App.MainWindow != null)
            {
                var hwnd = WindowNative.GetWindowHandle(App.MainWindow);
                InitializeWithWindow.Initialize(picker, hwnd);
            }

            var file = await picker.PickSingleFileAsync();
            return file?.Path;
        }
    }
}
