namespace DasGoImp;

public partial class SavedRoutesPage : ContentPage
{
    public SavedRoutesPage()
    {
        InitializeComponent();
        SavedRoutesList.ItemsSource = RouteDataStore.SavedRoutes;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await RouteDataStore.RefreshSavedRoutesForCurrentUserAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Unable to load saved routes", ex.Message, "OK");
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
