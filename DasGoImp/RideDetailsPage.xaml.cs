using DasGoImp.Routing;
using DasGoImp.Views;
using DasGoImp.Views.Components;

namespace DasGoImp;

public partial class RideDetailsPage : ContentPage
{
    private readonly RouteSelection _route;
    private readonly List<RideRecommendationOption> _recommendations;
    private readonly List<RecommendationCardView> _cardViews = [];
    private RideRecommendationOption _selectedRecommendation;
    private bool _isMapReady;
    private CancellationTokenSource? _snapCts;

    public RideDetailsPage(RouteSelection? route = null)
    {
        InitializeComponent();
        _route = route ?? new RouteSelection(RouteDataStore.DefaultStartingPoint, RouteDataStore.DefaultDestination);
        _recommendations = RouteDataStore.GetRecommendationsForRoute(_route);
        _selectedRecommendation = _recommendations[0];

        BuildRecommendationCards();
        BindPageData();
        LoadMapAsync();
    }

    private void BuildRecommendationCards()
    {
        RecommendationsHost.Children.Clear();
        _cardViews.Clear();

        for (var i = 0; i < _recommendations.Count; i++)
        {
            var option = _recommendations[i];
            var card = new RecommendationCardView(option, isSelected: i == 0);
            card.CardSelected += (_, selected) => ApplySelectedRecommendation(selected);
            card.FareTapped += async (_, selected) =>
            {
                ApplySelectedRecommendation(selected);
                await Navigation.PushAsync(new EstimatedFarePage(_route, selected));
            };

            _cardViews.Add(card);
            RecommendationsHost.Children.Add(card);
        }
    }

    private void BindPageData()
    {
        RouteTitleLabel.Text = _route.RouteTitle;
        ApplySelectedRecommendation(_selectedRecommendation);
    }

    private void ApplySelectedRecommendation(RideRecommendationOption option)
    {
        _selectedRecommendation = option;
        RouteStatsLabel.Text = option.SummaryStatsText;
        TotalFareLabel.Text = option.FormattedFare;
        CollapsedSummaryLabel.Text = $"{option.FormattedFare} · {option.DurationText}";

        foreach (var card in _cardViews)
            card.SetSelected(ReferenceEquals(card.Option, option));

        TripGuideView.BindOption(option, _route.Destination.Name);

        if (_isMapReady)
            _ = RenderSelectedRouteOnMapAsync();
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
        await RenderSelectedRouteOnMapAsync();
    }

    private async Task RenderSelectedRouteOnMapAsync()
    {
        _snapCts?.Cancel();
        _snapCts?.Dispose();
        _snapCts = new CancellationTokenSource();
        var token = _snapCts.Token;
        var optionToSnap = _selectedRecommendation;

        try
        {
            var snapped = await RoadGeometryService.SnapOptionAsync(_route, optionToSnap, token);
            if (token.IsCancellationRequested)
                return;

            var bottomPad = (int)Math.Round(BottomSheet.VisibleHeight > 0 ? BottomSheet.VisibleHeight : 240);
            var script = $"window.setRouteBottomPadding({bottomPad}, false); " +
                         MapRouteBridge.BuildRenderScript(_route, snapped);
            await MapWebView.EvaluateJavaScriptAsync(script);
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer card selection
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
        CollapsedSummaryPill.IsVisible = e.State == BottomSheetState.Collapsed;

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

    private async void OnFareCardTapped(object? sender, TappedEventArgs e)
    {
        await Navigation.PushAsync(new EstimatedFarePage(_route, _selectedRecommendation));
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (Navigation.NavigationStack.Count > 1)
            await Navigation.PopAsync();
        else if (Navigation.ModalStack.Count > 0)
            await Navigation.PopModalAsync();
    }
}
