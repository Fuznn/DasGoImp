using DasGoImp.Services;

namespace DasGoImp;

public partial class SavedRoutesPage : ContentPage
{
    private bool _isLoading;
    private bool _hasLoadedOnce;
    private string? _lastLoadedUserId;

    public SavedRoutesPage()
    {
        InitializeComponent();
        SavedRoutesList.ItemsSource = RouteDataStore.SavedRoutes;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadSavedRoutesAsync();
    }

    private async Task LoadSavedRoutesAsync()
    {
        if (_isLoading)
            return;

        _isLoading = true;
        var currentUserId = AuthService.CurrentUser?.Id;
        var shouldShowSkeleton = AuthService.IsSignedIn &&
            (!_hasLoadedOnce ||
             !string.Equals(_lastLoadedUserId, currentUserId, StringComparison.Ordinal) ||
             RouteDataStore.SavedRoutes.Count == 0);

        if (shouldShowSkeleton)
        {
            SavedRoutesList.IsVisible = false;
            SavedSkeleton.IsLoading = true;
        }

        try
        {
            await RouteDataStore.RefreshSavedRoutesForCurrentUserAsync();
            _hasLoadedOnce = true;
            _lastLoadedUserId = currentUserId;
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to load saved routes", ex.Message, "OK");
        }
        finally
        {
            SavedRoutesList.IsVisible = true;
            SavedSkeleton.IsLoading = false;
            _isLoading = false;
        }
    }

    private async void OnRouteClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: RouteSelection selectedRoute })
        {
            await Navigation.PushAsync(new RecommendRoutePage(selectedRoute));
        }
    }
}
