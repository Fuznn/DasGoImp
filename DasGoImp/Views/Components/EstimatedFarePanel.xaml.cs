using DasGoImp.Routing;

namespace DasGoImp.Views.Components;

public partial class EstimatedFarePanel : ContentView
{
    private RideRecommendationOption? _currentOption;
    private bool _isDiscounted;

    public EstimatedFarePanel()
    {
        InitializeComponent();
        _isDiscounted = ClassificationSelector.IsDiscounted;
        ClassificationSelector.ClassificationChanged += (_, isDiscounted) =>
        {
            _isDiscounted = isDiscounted;
            RebuildBreakdown();
        };
        Services.UserSettingsService.SettingsChanged += OnUserSettingsChanged;
    }

    private void OnUserSettingsChanged()
    {
        var index = (int)Services.UserSettingsService.DefaultPassengerType;
        if (MainThread.IsMainThread)
            ClassificationSelector.Select(index);
        else
            MainThread.BeginInvokeOnMainThread(() => ClassificationSelector.Select(index));
    }

    public string FormattedTotalFare { get; private set; } = "₱13.00";

    public event EventHandler<string>? FormattedFareChanged;

    public void BindOption(RideRecommendationOption option)
    {
        _currentOption = option;
        RebuildBreakdown();
    }

    private void RebuildBreakdown()
    {
        if (_currentOption is null)
            return;

        FareRowsHost.Children.Clear();

        var transitLegs = _currentOption.Legs.Where(l => !l.IsWalk).ToList();
        decimal total = 0m;

        if (transitLegs.Count == 0)
        {
            var legFare = FareCalculator.ApplyPassengerDiscount(_currentOption.BaseFare, _isDiscounted);
            total = legFare;
            FareRowsHost.Children.Add(BuildFareRow(_currentOption.FareBreakdownLabel, legFare));
        }
        else
        {
            foreach (var leg in transitLegs)
            {
                var legFare = FareCalculator.ApplyPassengerDiscount(leg.Fare, _isDiscounted);
                total += legFare;
                var label = $"{leg.RouteName.ToUpperInvariant()} ({leg.DistanceKm:0.#} KM):";
                FareRowsHost.Children.Add(BuildFareRow(label, legFare));
            }
        }

        FormattedTotalFare = $"₱{total:0.00}";
        TotalEstimatedFareLabel.Text = FormattedTotalFare;
        FormattedFareChanged?.Invoke(this, FormattedTotalFare);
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
}

