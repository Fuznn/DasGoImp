using DasGoImp.Services;

namespace DasGoImp;

public partial class SetRoutePage : ContentPage
{
    private bool _isSavedTabSelected;
    private bool _isDestinationActive;
    private bool _suppressTextChanged;
    private bool _isLocating;
    private PlaceItem? _selectedStartPlace;
    private PlaceItem? _selectedDestinationPlace;
    private CancellationTokenSource? _onlineSearchCts;

    public SetRoutePage(string? initialSearchQuery = null)
    {
        InitializeComponent();
        RefreshPlacesList();

        if (!string.IsNullOrWhiteSpace(initialSearchQuery))
        {
            SetActiveInput(isDestination: true);
            DestEntry.Text = initialSearchQuery;
        }
        else
        {
            SetActiveInput(isDestination: false);
        }
    }

    private void SetActiveInput(bool isDestination)
    {
        _isDestinationActive = isDestination;
        StartInputBorder.StrokeThickness = isDestination ? 0 : 1;
        DestInputBorder.StrokeThickness = isDestination ? 1 : 0;
    }

    private void OnStartInputTapped(object? sender, TappedEventArgs e)
    {
        SetActiveInput(isDestination: false);
        StartEntry.Focus();
    }

    private void OnDestInputTapped(object? sender, TappedEventArgs e)
    {
        SetActiveInput(isDestination: true);
        DestEntry.Focus();
    }

    private void OnStartEntryFocused(object? sender, FocusEventArgs e)
    {
        SetActiveInput(isDestination: false);
        RefreshPlacesList(StartEntry.Text);
    }

    private void OnDestEntryFocused(object? sender, FocusEventArgs e)
    {
        SetActiveInput(isDestination: true);
        RefreshPlacesList(DestEntry.Text);
    }

    private void OnSearchEntryTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_suppressTextChanged)
            return;

        if (ReferenceEquals(sender, StartEntry))
        {
            _selectedStartPlace = null;
            SetActiveInput(isDestination: false);
        }
        else if (ReferenceEquals(sender, DestEntry))
        {
            _selectedDestinationPlace = null;
            SetActiveInput(isDestination: true);
        }

        RefreshPlacesList(e.NewTextValue);
    }

    private void OnRecentTabClicked(object? sender, EventArgs e) => SelectTab(isSaved: false);

    private void OnSavedTabClicked(object? sender, EventArgs e) => SelectTab(isSaved: true);

    private void SelectTab(bool isSaved)
    {
        _isSavedTabSelected = isSaved;
        var activeColor = Color.FromArgb("#F6A000");
        var inactiveText = Color.FromArgb("#111111");
        SavedTabButton.BackgroundColor = isSaved ? activeColor : Colors.Transparent;
        SavedTabButton.TextColor = isSaved ? Colors.White : inactiveText;
        RecentTabButton.BackgroundColor = isSaved ? Colors.Transparent : activeColor;
        RecentTabButton.TextColor = isSaved ? inactiveText : Colors.White;
        RefreshPlacesList(GetActiveFilterQuery());
    }

    private string? GetActiveFilterQuery() => _isDestinationActive
        ? (_selectedDestinationPlace is null ? DestEntry.Text : null)
        : (_selectedStartPlace is null ? StartEntry.Text : null);

    private void RefreshPlacesList(string? filterText = null)
    {
        _onlineSearchCts?.Cancel();
        _onlineSearchCts?.Dispose();
        _onlineSearchCts = null;

        var query = filterText?.Trim();
        var localList = PlaceSearchService.FilterLocal(query, _isSavedTabSelected);
        PlacesCollectionView.ItemsSource = localList;

        if (!_isSavedTabSelected && !string.IsNullOrWhiteSpace(query) && query.Length >= 3)
            _ = AppendOnlineResultsAsync(query, localList);
    }

    private async Task AppendOnlineResultsAsync(string query, List<PlaceItem> localList)
    {
        var cts = new CancellationTokenSource();
        _onlineSearchCts = cts;
        var token = cts.Token;

        try
        {
            var uniqueOnline = await PlaceSearchService.SearchDebouncedOnlineAsync(query, localList, token);
            if (token.IsCancellationRequested || _isSavedTabSelected || uniqueOnline.Count == 0)
                return;

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (token.IsCancellationRequested || _isSavedTabSelected)
                    return;

                var activeQuery = GetActiveFilterQuery()?.Trim();
                if (!string.Equals(activeQuery, query, StringComparison.OrdinalIgnoreCase))
                    return;

                PlacesCollectionView.ItemsSource = localList.Concat(uniqueOnline).ToList();
            });
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async void OnUseCurrentLocationTapped(object? sender, TappedEventArgs e)
    {
        if (_isLocating)
            return;

        SetLocatingState(true);
        try
        {
            var result = await LocationService.GetCurrentLocationAsync();
            if (!result.IsSuccess || result.Location is null)
            {
                if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
                    await DisplayAlert(result.ErrorTitle ?? "Location unavailable", result.ErrorMessage, "OK");
                return;
            }

            var currentPlace = await LocationService.BuildPlaceFromLocationAsync(result.Location);
            WithSuppressedTextChanged(() =>
            {
                _selectedStartPlace = currentPlace;
                StartEntry.Text = currentPlace.Name;
                StartEntry.Unfocus();
            });

            if (_selectedDestinationPlace is not null)
            {
                await NavigateToRecommendationAsync(currentPlace, _selectedDestinationPlace);
                return;
            }

            SetActiveInput(isDestination: true);
            RefreshPlacesList();
            DestEntry.Focus();
        }
        finally
        {
            SetLocatingState(false);
        }
    }

    private void WithSuppressedTextChanged(Action action)
    {
        _suppressTextChanged = true;
        try { action(); }
        finally { _suppressTextChanged = false; }
    }

    private void SetLocatingState(bool isLocating)
    {
        _isLocating = isLocating;
        StartLocateIcon.IsVisible = !isLocating;
        StartLocateSpinner.IsVisible = isLocating;
        StartLocateSpinner.IsRunning = isLocating;
        RowLocateSpinner.IsVisible = isLocating;
        RowLocateSpinner.IsRunning = isLocating;
    }

    private async void OnPlaceItemTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not PlaceItem tappedPlace)
            return;

        if (!_isDestinationActive)
        {
            WithSuppressedTextChanged(() =>
            {
                _selectedStartPlace = tappedPlace;
                StartEntry.Text = tappedPlace.Name;
                StartEntry.Unfocus();
            });
            SetActiveInput(isDestination: true);
            RefreshPlacesList();

            if (_selectedDestinationPlace is not null)
                await NavigateToRecommendationAsync(tappedPlace, _selectedDestinationPlace);
            return;
        }

        WithSuppressedTextChanged(() =>
        {
            _selectedDestinationPlace = tappedPlace;
            DestEntry.Text = tappedPlace.Name;
            DestEntry.Unfocus();
        });

        var startPlace = await ResolveStartPlaceAsync();
        if (startPlace is not null)
            await NavigateToRecommendationAsync(startPlace, tappedPlace);
    }

    private async void OnEntryCompleted(object? sender, EventArgs e)
    {
        if (ReferenceEquals(sender, StartEntry) && string.IsNullOrWhiteSpace(DestEntry.Text))
        {
            SetActiveInput(isDestination: true);
            DestEntry.Focus();
            return;
        }

        var startPlace = await ResolveStartPlaceAsync();
        if (startPlace is null)
            return;

        var destPlace = await ResolveOrAlertAsync(
            _selectedDestinationPlace,
            DestEntry.Text,
            "We couldn't find that place in Dasmariñas. Try a nearby landmark or pick from the list.");
        if (destPlace is not null)
            await NavigateToRecommendationAsync(startPlace, destPlace);
    }

    private Task<PlaceItem?> ResolveStartPlaceAsync()
    {
        if (_selectedStartPlace is null && string.IsNullOrWhiteSpace(StartEntry.Text))
            return Task.FromResult<PlaceItem?>(RouteDataStore.DefaultStartingPoint);

        return ResolveOrAlertAsync(
            _selectedStartPlace,
            StartEntry.Text,
            "We couldn't find that starting point in Dasmariñas. Try a nearby landmark or pick from the list.");
    }

    private async Task<PlaceItem?> ResolveOrAlertAsync(PlaceItem? selected, string? text, string notFoundMessage)
    {
        if (selected is not null)
            return selected;

        var resolved = await PlaceSearchService.ResolveAsync(text);
        if (resolved is null)
            await DisplayAlert("Place not found", notFoundMessage, "OK");
        return resolved;
    }

    private async Task NavigateToRecommendationAsync(PlaceItem startPlace, PlaceItem destinationPlace)
    {
        var route = new RouteSelection(startPlace, destinationPlace);
        await Navigation.PushAsync(new RecommendRoutePage(route));
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (Navigation.NavigationStack.Count > 1)
            await Navigation.PopAsync();
        else if (Navigation.ModalStack.Count > 0)
            await Navigation.PopModalAsync();
    }
}
