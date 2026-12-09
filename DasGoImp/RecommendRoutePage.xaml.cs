using DasGoImp.Routing;
using DasGoImp.Services;
using DasGoImp.Views;
using DasGoImp.Views.Components;

namespace DasGoImp;

public enum RoutePipelineStep
{
    Overview,
    RideDetails,
    EstimatedFare
}

public partial class RecommendRoutePage : ContentPage
{
    private readonly RouteSelection _route;
    private readonly List<RideRecommendationOption> _recommendations;
    private RideRecommendationOption _selectedRecommendation;
    private RoutePipelineStep _currentStep;
    private bool _isMapReady;
    private bool _isTransitioningStep;
    private CancellationTokenSource? _snapCts;

    public RecommendRoutePage(
        RouteSelection? route = null,
        RoutePipelineStep initialStep = RoutePipelineStep.Overview)
    {
        InitializeComponent();
        _route = route ?? new RouteSelection(RouteDataStore.DefaultStartingPoint, RouteDataStore.DefaultDestination);
        _recommendations = RouteDataStore.GetRecommendationsForRoute(_route);
        _selectedRecommendation = _recommendations[0];

        BindPanels();
        ApplyStepImmediate(initialStep);
        LoadMapAsync();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var isSaved = await RouteDataStore.IsRouteSavedForCurrentUserAsync(_route);
            OverviewPanel.SetSavedState(isSaved);
        }
        catch
        {
            // Keep route planner usable even if saved-state lookup fails transiently.
        }
    }

    protected override bool OnBackButtonPressed()
    {
        if (_currentStep != RoutePipelineStep.Overview)
        {
            _ = NavigatePipelineBackAsync();
            return true;
        }

        return base.OnBackButtonPressed();
    }

    private void BindPanels()
    {
        CollapsedRouteSubtitle.Text = _route.RouteTitle;
        OverviewPanel.BindRoute(_route);
        RideDetailsPanel.BindRoute(_route, _recommendations, _selectedRecommendation);
        EstimatedFarePanel.BindOption(_selectedRecommendation);

        OverviewPanel.RouteCardTapped += OnRouteCardTapped;
        OverviewPanel.SaveRouteClicked += OnSaveRouteClicked;
        OverviewPanel.FindMyRideClicked += (_, _) => _ = TransitionToStepAsync(RoutePipelineStep.RideDetails, isForward: true);

        RideDetailsPanel.RecommendationSelected += (_, option) => SelectRecommendation(option);
        RideDetailsPanel.FareDetailsRequested += (_, option) =>
        {
            if (!ReferenceEquals(_selectedRecommendation, option))
                SelectRecommendation(option);

            _ = TransitionToStepAsync(RoutePipelineStep.EstimatedFare, isForward: true);
        };

        EstimatedFarePanel.FormattedFareChanged += (_, _) => UpdateSheetHeader();
    }

    private void SelectRecommendation(RideRecommendationOption option)
    {
        _selectedRecommendation = option;
        EstimatedFarePanel.BindOption(option);
        UpdateSheetHeader();

        if (_isMapReady)
            _ = RenderSelectedRouteOnMapAsync();
    }

    private void ApplyStepImmediate(RoutePipelineStep step)
    {
        _currentStep = step;
        OverviewPanel.IsVisible = step == RoutePipelineStep.Overview;
        RideDetailsPanel.IsVisible = step == RoutePipelineStep.RideDetails;
        EstimatedFarePanel.IsVisible = step == RoutePipelineStep.EstimatedFare;
        UpdateSheetHeader();
    }

    private async Task TransitionToStepAsync(RoutePipelineStep targetStep, bool isForward)
    {
        if (_isTransitioningStep || targetStep == _currentStep)
            return;

        _isTransitioningStep = true;
        var outgoing = GetPanelForStep(_currentStep);
        var incoming = GetPanelForStep(targetStep);

        try
        {
            var slideOffset = isForward ? 24.0 : -24.0;
            outgoing.AbortAnimation("StepFadeOut");
            incoming.AbortAnimation("StepFadeIn");

            await Task.WhenAll(
                outgoing.FadeTo(0, 100, Easing.CubicIn),
                outgoing.TranslateTo(-slideOffset, 0, 100, Easing.CubicIn));

            outgoing.IsVisible = false;
            outgoing.Opacity = 1;
            outgoing.TranslationX = 0;

            incoming.Opacity = 0;
            incoming.TranslationX = slideOffset;
            incoming.IsVisible = true;

            _currentStep = targetStep;
            UpdateSheetHeader();

            if (isForward && BottomSheet.CurrentState == BottomSheetState.Collapsed)
                BottomSheet.SnapToState(BottomSheetState.Half, animate: true);

            await Task.WhenAll(
                incoming.FadeTo(1, 150, Easing.CubicOut),
                incoming.TranslateTo(0, 0, 150, Easing.CubicOut));
        }
        finally
        {
            outgoing.Opacity = 1;
            outgoing.TranslationX = 0;
            incoming.Opacity = 1;
            incoming.TranslationX = 0;
            _isTransitioningStep = false;
        }
    }

    private View GetPanelForStep(RoutePipelineStep step) => step switch
    {
        RoutePipelineStep.RideDetails => RideDetailsPanel,
        RoutePipelineStep.EstimatedFare => EstimatedFarePanel,
        _ => OverviewPanel
    };

    private void UpdateSheetHeader()
    {
        SheetBackButton.IsVisible = _currentStep != RoutePipelineStep.Overview;
        SheetTitleLabel.Text = _currentStep switch
        {
            RoutePipelineStep.RideDetails => "Ride Details",
            RoutePipelineStep.EstimatedFare => "Estimated Fare",
            _ => "Route Overview"
        };

        var isCollapsed = BottomSheet.CurrentState == BottomSheetState.Collapsed;
        CollapsedRouteSubtitle.IsVisible = isCollapsed && _currentStep == RoutePipelineStep.Overview;
        CollapsedSummaryPill.IsVisible = isCollapsed && _currentStep != RoutePipelineStep.Overview;
        CollapsedSummaryLabel.Text = _currentStep == RoutePipelineStep.EstimatedFare
            ? EstimatedFarePanel.FormattedTotalFare
            : $"{_selectedRecommendation.FormattedFare} · {_selectedRecommendation.DurationText}";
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

    private async void OnMapNavigated(object? sender, WebNavigatedEventArgs e)
    {
        MapSkeleton.IsLoading = false;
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
        UpdateSheetHeader();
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
        => await LocateButton.LocateOnMapAsync(MapWebView, this);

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

    private async void OnSaveRouteClicked(object? sender, EventArgs e)
    {
        if (!AuthService.IsSignedIn)
        {
            await DisplayAlert("Sign in required", "Please sign in to save routes to your account.", "OK");
            return;
        }

        try
        {
            var added = await RouteDataStore.TrySaveRouteAsync(_route);
            OverviewPanel.SetSavedState(true);
            await DisplayAlert(
                added ? "Route Saved" : "Already Saved",
                added
                    ? $"{_route.RouteTitle} has been added to your Saved Routes."
                    : $"{_route.RouteTitle} is already in your Saved Routes.",
                "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Save Failed", ex.Message, "OK");
        }
    }

    private async void OnRouteCardTapped(object? sender, EventArgs e)
    {
        if (_currentStep == RoutePipelineStep.Overview && Navigation.NavigationStack.Count > 1)
            await Navigation.PopAsync();
    }

    private async void OnBackClicked(object? sender, EventArgs e)
        => await NavigatePipelineBackAsync();

    private async Task NavigatePipelineBackAsync()
    {
        switch (_currentStep)
        {
            case RoutePipelineStep.EstimatedFare:
                await TransitionToStepAsync(RoutePipelineStep.RideDetails, isForward: false);
                return;
            case RoutePipelineStep.RideDetails:
                await TransitionToStepAsync(RoutePipelineStep.Overview, isForward: false);
                return;
            default:
                if (Navigation.NavigationStack.Count > 1)
                    await Navigation.PopAsync();
                else if (Navigation.ModalStack.Count > 0)
                    await Navigation.PopModalAsync();
                return;
        }
    }
}
