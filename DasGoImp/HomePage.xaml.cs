using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using DasGoImp.Services;
using DasGoImp.Views;

namespace DasGoImp;

public partial class HomePage : ContentPage
{
    private static readonly HttpClient SearchClient = CreateSearchClient();
    private bool _isNavigatingToSetRoute;
    private bool _hasAutoLocated;

    public HomePage()
    {
        InitializeComponent();
        MapWebView.Navigated += OnMapNavigated;
        LoadMapAsync();
    }

    private async void OnMapNavigated(object? sender, WebNavigatedEventArgs e)
    {
        MapSkeleton.IsLoading = false;

        if (_hasAutoLocated)
            return;

        _hasAutoLocated = true;
        if (!UserSettingsService.AutoLocateOnStart)
            return;

        try
        {
            await LocateButton.LocateOnMapAsync(MapWebView, this);
        }
        catch
        {
            // Keep map centered on Dasmariñas if auto-locate is denied or unavailable.
        }
    }

    private static HttpClient CreateSearchClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("DasGoImp", "1.0"));
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");
        return client;
    }

    private async void LoadMapAsync()
    {
        try
        {
            MapWebView.Source = await MapAssetLoader.CreateWebViewSourceAsync();
        }
        catch (Exception ex)
        {
            MapSkeleton.IsLoading = false;
            await DisplayAlert("Map unavailable", $"The map could not be loaded. {ex.Message}", "OK");
        }
    }

    private async void OnSearchBarFocused(object? sender, FocusEventArgs e)
    {
        PlaceSearchBar.Unfocus();
        await OpenSetRoutePageAsync();
    }

    private async void OnSearchBarTapped(object? sender, TappedEventArgs e)
    {
        PlaceSearchBar.Unfocus();
        await OpenSetRoutePageAsync();
    }

    private async void OnSearchButtonPressed(object? sender, EventArgs e) => await OpenSetRoutePageAsync();

    private async void OnSearchButtonClicked(object? sender, EventArgs e) => await OpenSetRoutePageAsync();

    private async Task OpenSetRoutePageAsync()
    {
        if (_isNavigatingToSetRoute)
            return;

        _isNavigatingToSetRoute = true;
        try
        {
            var initialQuery = PlaceSearchBar.Text?.Trim();
            PlaceSearchBar.Text = string.Empty;
            PlaceSearchBar.Unfocus();
            await Navigation.PushAsync(new SetRoutePage(initialQuery));
        }
        finally
        {
            _isNavigatingToSetRoute = false;
        }
    }

    private async Task SearchPlaceAsync()
    {
        var query = PlaceSearchBar.Text?.Trim();
        if (string.IsNullOrWhiteSpace(query))
            return;

        try
        {
            var url = $"https://nominatim.openstreetmap.org/search?format=jsonv2&limit=1&q={Uri.EscapeDataString(query)}";
            var results = await SearchClient.GetFromJsonAsync<List<PlaceSearchResult>>(url);
            var place = results?.FirstOrDefault();
            if (place is null || !double.TryParse(place.Latitude, CultureInfo.InvariantCulture, out var latitude) ||
                !double.TryParse(place.Longitude, CultureInfo.InvariantCulture, out var longitude))
            {
                await DisplayAlert("Place not found", "Try a nearby landmark or a more specific place name.", "OK");
                return;
            }

            await MapWebView.EvaluateJavaScriptAsync($"window.setMapCenter({latitude.ToString(CultureInfo.InvariantCulture)}, {longitude.ToString(CultureInfo.InvariantCulture)}, 16);");
            PlaceSearchBar.Unfocus();
        }
        catch (Exception)
        {
            await DisplayAlert("Search unavailable", "Place search could not connect. Please try again when you have an internet connection.", "OK");
        }
    }

    private async void OnLocateClicked(object? sender, EventArgs e)
    {
        await LocateButton.LocateOnMapAsync(MapWebView, this);
    }

    private sealed class PlaceSearchResult
    {
        [JsonPropertyName("lat")]
        public string Latitude { get; set; } = string.Empty;

        [JsonPropertyName("lon")]
        public string Longitude { get; set; } = string.Empty;
    }
}
