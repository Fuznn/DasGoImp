namespace DasGoImp.Views.Components;

public partial class RouteOverviewPanel : ContentView
{
    public RouteOverviewPanel()
    {
        InitializeComponent();
    }

    public event EventHandler? RouteCardTapped;
    public event EventHandler? SaveRouteClicked;
    public event EventHandler? FindMyRideClicked;

    public void BindRoute(RouteSelection route)
    {
        StartPlaceNameLabel.Text = route.StartingPoint.Name;
        StartPlaceAddressLabel.Text = route.StartingPoint.Address;
        DestPlaceNameLabel.Text = route.Destination.Name;
        DestPlaceAddressLabel.Text = route.DestinationSubtitleWithDistance;
    }

    public void SetSavedState(bool isSaved)
    {
        SaveRouteButton.Text = isSaved ? "SAVED" : "SAVE ROUTE";
    }

    private void OnRouteCardTapped(object? sender, TappedEventArgs e)
    {
        RouteCardTapped?.Invoke(this, EventArgs.Empty);
    }

    private void OnSaveRouteClicked(object? sender, EventArgs e)
    {
        SaveRouteClicked?.Invoke(this, EventArgs.Empty);
    }

    private void OnFindMyRideTapped(object? sender, TappedEventArgs e)
    {
        FindMyRideClicked?.Invoke(this, EventArgs.Empty);
    }
}

