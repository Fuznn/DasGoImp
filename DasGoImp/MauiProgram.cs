using Microsoft.Extensions.Logging;

namespace DasGoImp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            DasGoImp.Data.AppDataServices.ConfigureFirebase();

#if ANDROID
            Microsoft.Maui.Handlers.WebViewHandler.Mapper.AppendToMapping("DasGoMapWebView", (handler, _) =>
            {
                var settings = handler.PlatformView.Settings;
                settings.JavaScriptEnabled = true;
                settings.DomStorageEnabled = true;
                settings.DatabaseEnabled = true;
                settings.AllowFileAccess = true;
                settings.AllowContentAccess = true;
                settings.BlockNetworkLoads = false;
                settings.BlockNetworkImage = false;
                settings.MixedContentMode = Android.Webkit.MixedContentHandling.AlwaysAllow;
                handler.PlatformView.SetWebChromeClient(new Android.Webkit.WebChromeClient());
            });
#endif

            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("DasGoAuthEntry", (handler, view) =>
            {
                if (view is not DasGoImp.Views.Components.AuthEntry)
                {
                    return;
                }

#if ANDROID
                handler.PlatformView.Background = null;
                handler.PlatformView.SetPadding(0, 0, 0, 0);
#elif WINDOWS
                handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
                handler.PlatformView.Background = new Microsoft.UI.Xaml.Media.SolidColorBrush(Microsoft.UI.Colors.Transparent);
                handler.PlatformView.FocusVisualPrimaryThickness = new Microsoft.UI.Xaml.Thickness(0);
                handler.PlatformView.FocusVisualSecondaryThickness = new Microsoft.UI.Xaml.Thickness(0);
#elif IOS || MACCATALYST
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#endif
            });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
