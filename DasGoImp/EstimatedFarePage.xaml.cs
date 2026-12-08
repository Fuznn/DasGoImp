using DasGoImp.Routing;
using DasGoImp.Views;
using DasGoImp.Views.Components;

namespace DasGoImp;

public partial class EstimatedFarePage : ContentPage
{
    private readonly RouteSelection _route;
    private readonly RideRecommendationOption _rideOption;
    private bool _isMapReady;
    private CancellationTokenSource? _snapCts;

    public EstimatedFarePage(RouteSelection? route = null, RideRecommendationOption? rideOption = null)
    {
        InitializeComponent();
        _route = route ?? new RouteSelection(RouteDataStore.DefaultStartingPoint, RouteDataStore.DefaultDestination);
        _rideOption = rideOption ?? RouteDataStore.GetRecommendationsForRoute(_route)[0];

        ClassificationSelector.ClassificationChanged += (_, isDiscounted) => UpdateFareBreakdown(isDiscounted);
        UpdateFareBreakdown(isDiscounted: ClassificationSelector.IsDiscounted);
        LoadMapAsync();
    }

    private void UpdateFareBreakdown(bool isDiscounted)
    {
        FareRowsHost.Children.Clear();

        var transitLegs = _rideOption.Legs.Where(l => !l.IsWalk).ToList();
        decimal total = 0m;

        if (transitLegs.Count == 0)
        {
            var legFare = FareCalculator.ApplyPassengerDiscount(_rideOption.BaseFare, isDiscounted);
            total = legFare;
            FareRowsHost.Children.Add(BuildFareRow(_rideOption.FareBreakdownLabel, legFare));
        }
        else
        {
            foreach (var leg in transitLegs)
            {
                var legFare = FareCalculator.ApplyPassengerDiscount(leg.Fare, isDiscounted);
                total += legFare;
                var label = $"{leg.RouteName.ToUpperInvariant()} ({leg.DistanceKm:0.#} KM):";
                FareRowsHost.Children.Add(BuildFareRow(label, legFare));
            }
        }

        var formattedTotal = $"₱{total:0.00}";
        TotalEstimatedFareLabel.Text = formattedTotal;
        CollapsedFareLabel.Text = formattedTotal;
    }

    private static Grid BuildFareRow(string labelText, decimal amount)
    {
        var row = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 8
        };

        row.Add(new Label
        {
            Text = labelText,
            FontSize = 11.5,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#111111"),
            LineBreakMode = LineBreakMode.TailTruncation
        }, 0, 0);

        row.Add(new Label
        {
            Text = $"₱{amount:0.00}",
            FontSize = 11.5,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#111111")
        }, 1, 0);

        return row;
    }

    private async void LoadMapAsync()
    {
        try
        {
            MapWebView.Source = await MapAssetLoader.CreateWebViewSourceAsync();
        }
        catch
        {
            // Keep UI functional even if map asset fails
        }
    }

    private async void OnMapNavigated(object? sender, WebNavigatedEventArgs e)
    {
        _isMapReady = true;
        _snapCts?.Cancel();
        _snapCts?.Dispose();
        _snapCts = new CancellationTokenSource();
        var token = _snapCts.Token;

        try
        {
            var snapped = await RoadGeometryService.SnapOptionAsync(_route, _rideOption, token);
            if (token.IsCancellationRequested)
                return;

            var bottomPad = (int)Math.Round(BottomSheet.VisibleHeight > 0 ? BottomSheet.VisibleHeight : 240);
            var script = $"window.setRouteBottomPadding({bottomPad}, false); " +
                         MapRouteBridge.BuildRenderScript(_route, snapped);
            await MapWebView.EvaluateJavaScriptAsync(script);
        }
        catch (OperationCanceledException)
        {
            // Superseded
        }
        catch
        {
            // Ignore JS evaluation errors while map is initializing
        }
    }

    private void OnBottomSheetVisibleHeightChanged(object? sender, double visibleHeight)
    {
        MapControlsOverlay.TranslationY = -(visibleHeight + 14);
        var hideControls = Height > 0 && visibleHeight > Height * 0.78;
        MapControlsOverlay.IsVisible = !hideControls;
    }

    private async void OnBottomSheetStateChanged(object? sender, BottomSheetStateChangedEventArgs e)
    {
        CollapsedFarePill.IsVisible = e.State == BottomSheetState.Collapsed;

        if (!_isMapReady)
            return;

        try
        {
            var bottomPad = (int)Math.Round(e.VisibleHeight);
            await MapWebView.EvaluateJavaScriptAsync($"window.setRouteBottomPadding({bottomPad}, true);");
        }
        catch
        {
            // Ignore transient JS errors
        }
    }

    private async void OnLocateClicked(object? sender, EventArgs e)
    {
        await LocateButton.LocateOnMapAsync(MapWebView, this);
    }

    private async void OnRefitRouteTapped(object? sender, TappedEventArgs e)
    {
        if (!_isMapReady)
            return;

        try
        {
            await MapWebView.EvaluateJavaScriptAsync("window.refitTransitRoute();");
        }
        catch
        {
            // Ignore transient JS errors
        }
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (Navigation.NavigationStack.Count > 1)
            await Navigation.PopAsync();
        else if (Navigation.ModalStack.Count > 0)
            await Navigation.PopModalAsync();
    }
}
