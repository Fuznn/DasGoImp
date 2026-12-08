namespace DasGoImp.Views.Components;

public partial class RideDetailsPanel : ContentView
{
    private readonly List<RecommendationCardView> _cardViews = [];
    private RouteSelection? _route;
    private RideRecommendationOption? _selectedOption;

    public RideDetailsPanel()
    {
        InitializeComponent();
    }

    public event EventHandler<RideRecommendationOption>? RecommendationSelected;
    public event EventHandler<RideRecommendationOption>? FareDetailsRequested;

    public void BindRoute(
        RouteSelection route,
        IReadOnlyList<RideRecommendationOption> recommendations,
        RideRecommendationOption selectedOption)
    {
        _route = route;
        _selectedOption = selectedOption;
        RouteTitleLabel.Text = route.RouteTitle;

        RecommendationsHost.Children.Clear();
        _cardViews.Clear();

        foreach (var option in recommendations)
        {
            var isSelected = ReferenceEquals(option, selectedOption);
            var card = new RecommendationCardView(option, isSelected);
            card.CardSelected += (_, selected) => SelectOption(selected, raiseSelectionEvent: true);
            card.FareTapped += (_, selected) =>
            {
                SelectOption(selected, raiseSelectionEvent: true);
                FareDetailsRequested?.Invoke(this, selected);
            };

            _cardViews.Add(card);
            RecommendationsHost.Children.Add(card);
        }

        ApplyOptionVisuals(selectedOption);
    }

    private void SelectOption(RideRecommendationOption option, bool raiseSelectionEvent)
    {
        _selectedOption = option;
        ApplyOptionVisuals(option);

        if (raiseSelectionEvent)
            RecommendationSelected?.Invoke(this, option);
    }

    private void ApplyOptionVisuals(RideRecommendationOption option)
    {
        RouteStatsLabel.Text = option.SummaryStatsText;
        TotalFareLabel.Text = option.FormattedFare;

        foreach (var card in _cardViews)
            card.SetSelected(ReferenceEquals(card.Option, option));

        TripGuideView.BindOption(option, _route?.Destination.Name ?? string.Empty);
    }

    private void OnFareCardTapped(object? sender, TappedEventArgs e)
    {
        if (_selectedOption is not null)
            FareDetailsRequested?.Invoke(this, _selectedOption);
    }
}

