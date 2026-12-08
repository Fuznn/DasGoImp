using DasGoImp.Services;
using Microsoft.Maui.Devices.Sensors;

namespace DasGoImp.Views.Components;

public partial class CurrentLocationButton : ContentView
{
    private bool _isBusy;

    public CurrentLocationButton()
    {
        InitializeComponent();
    }

    public event EventHandler? Clicked;

    public void SetBusy(bool isBusy)
    {
        _isBusy = isBusy;
        CrosshairIcon.IsVisible = !isBusy;
        BusyIndicator.IsVisible = isBusy;
        BusyIndicator.IsRunning = isBusy;
        ButtonBorder.Opacity = isBusy ? 0.85 : 1.0;
    }

    public async Task<Location?> LocateOnMapAsync(WebView mapWebView, Page hostPage)
    {
        if (_isBusy)
            return null;

        SetBusy(true);
        try
        {
            var result = await LocationService.GetCurrentLocationAsync();
            if (!result.IsSuccess || result.Location is null)
            {
                if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
                {
                    await hostPage.DisplayAlert(
                        result.ErrorTitle ?? "Location unavailable",
                        result.ErrorMessage,
                        "OK");
                }
                return null;
            }

            var script = LocationService.BuildUserLocationScript(result.Location);
            await mapWebView.EvaluateJavaScriptAsync(script);
            return result.Location;
        }
        catch
        {
            await hostPage.DisplayAlert(
                "Location unavailable",
                "Your current location could not be shown on the map.",
                "OK");
            return null;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (_isBusy)
            return;

        Clicked?.Invoke(this, EventArgs.Empty);
    }
}

