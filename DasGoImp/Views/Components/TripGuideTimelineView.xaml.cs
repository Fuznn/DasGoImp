using DasGoImp.Routing;
using Microsoft.Maui.Controls.Shapes;

namespace DasGoImp.Views.Components;

public partial class TripGuideTimelineView : ContentView
{
    public TripGuideTimelineView()
    {
        InitializeComponent();
    }

    public void BindOption(RideRecommendationOption option, string destinationName)
    {
        StepsHost.Children.Clear();

        if (option.Legs.Count == 0)
        {
            StepsHost.Children.Add(BuildTransitStep(
                badgeText: option.VehicleBadgeText,
                colorHex: "#F6A000",
                routeLineTitle: option.ViaText,
                boardText: option.BoardAtText,
                details: [option.PlacardsInstruction, option.DropOffInstruction],
                connectorHeight: 84));
            StepsHost.Children.Add(BuildWalkStep(option.WalkInstruction));
            StepsHost.Children.Add(BuildDestinationStep(destinationName));
            return;
        }

        foreach (var leg in option.Legs)
        {
            if (leg.IsWalk)
            {
                var meters = Math.Max(30, (int)Math.Round(leg.DistanceKm * 1000));
                var distLabel = meters >= 1000 ? $"{leg.DistanceKm:0.##} km" : $"{meters}m";
                var walkText = leg.RouteId switch
                {
                    "walk-transfer" => $"Transfer walk ~{distLabel} ({leg.DurationMinutes} min) from {leg.FromStopName} to {leg.ToStopName}.",
                    "walk-direct" => $"Not directly served by transit routes — walk ~{distLabel} ({leg.DurationMinutes} min) along roads to {leg.ToStopName}.",
                    "walk-access" => $"Walk ~{distLabel} ({leg.DurationMinutes} min) from {leg.FromStopName} to board at {leg.ToStopName}.",
                    _ => $"Walk ~{distLabel} ({leg.DurationMinutes} min) from {leg.FromStopName} to {leg.ToStopName}."
                };
                StepsHost.Children.Add(BuildWalkStep(walkText));
            }
            else
            {
                var stopCount = Math.Max(1, leg.StopNames.Count - 1);
                var details = new List<string>
                {
                    $"Para vehicle with signage: \"{leg.Signage}\"",
                    $"Ride {stopCount} stop{(stopCount == 1 ? "" : "s")} (~{leg.DurationMinutes} mins, {leg.DistanceKm:0.#} km) • ₱{leg.Fare:0.00}",
                    $"Drop off at: {leg.ToStopName}"
                };

                StepsHost.Children.Add(BuildTransitStep(
                    badgeText: leg.VehicleBadgeText,
                    colorHex: leg.ColorHex,
                    routeLineTitle: leg.RouteName,
                    boardText: leg.FromStopName,
                    details: details,
                    connectorHeight: 96));
            }
        }

        StepsHost.Children.Add(BuildDestinationStep(destinationName));
    }

    private static View BuildTransitStep(
        string badgeText,
        string colorHex,
        string routeLineTitle,
        string boardText,
        IEnumerable<string> details,
        double connectorHeight)
    {
        var lineColor = Color.FromArgb(colorHex);
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(new GridLength(36)), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12
        };

        var leftCol = new VerticalStackLayout { HorizontalOptions = LayoutOptions.Center, Spacing = 0 };
        leftCol.Children.Add(new Border
        {
            WidthRequest = 30,
            HeightRequest = 30,
            StrokeThickness = 0,
            BackgroundColor = lineColor,
            StrokeShape = new RoundRectangle { CornerRadius = 15 },
            Content = new Label { Text = "🚌", FontSize = 14, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        });
        leftCol.Children.Add(new BoxView { WidthRequest = 3.5, HeightRequest = connectorHeight, Color = lineColor, HorizontalOptions = LayoutOptions.Center });

        var rightCol = new VerticalStackLayout { Spacing = 6, Margin = new Thickness(0, 0, 0, 14) };
        rightCol.Children.Add(new Border
        {
            StrokeThickness = 0,
            BackgroundColor = lineColor,
            StrokeShape = new RoundRectangle { CornerRadius = 6 },
            Padding = new Thickness(10, 4),
            HorizontalOptions = LayoutOptions.Start,
            Content = new Label { Text = badgeText, FontSize = 10.5, FontAttributes = FontAttributes.Bold, TextColor = Colors.White }
        });
        rightCol.Children.Add(new Label { Text = routeLineTitle, FontSize = 14.5, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#111111") });

        var boardLabel = new Label { FontSize = 12, TextColor = Color.FromArgb("#111111") };
        boardLabel.FormattedText = new FormattedString
        {
            Spans = { new Span { Text = "• Board At: ", FontAttributes = FontAttributes.Bold }, new Span { Text = boardText } }
        };
        rightCol.Children.Add(boardLabel);

        foreach (var line in details)
            rightCol.Children.Add(new Label { Text = $"• {line}", FontSize = 12, TextColor = Color.FromArgb("#333333"), LineBreakMode = LineBreakMode.WordWrap });

        grid.Add(leftCol, 0, 0);
        grid.Add(rightCol, 1, 0);
        return grid;
    }

    private static View BuildWalkStep(string walkInstruction)
    {
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(new GridLength(36)), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12
        };

        var leftCol = new VerticalStackLayout { HorizontalOptions = LayoutOptions.Center, Spacing = 0 };
        leftCol.Children.Add(new Border
        {
            WidthRequest = 30,
            HeightRequest = 30,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb("#CBD4E6"),
            StrokeShape = new RoundRectangle { CornerRadius = 15 },
            Content = new Label { Text = "🚶", FontSize = 14, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        });
        leftCol.Children.Add(new BoxView { WidthRequest = 3.5, HeightRequest = 34, Color = Color.FromArgb("#CBD4E6"), HorizontalOptions = LayoutOptions.Center });

        var label = new Label
        {
            Text = walkInstruction,
            FontSize = 12,
            TextColor = Color.FromArgb("#333333"),
            VerticalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 4, 0, 12),
            LineBreakMode = LineBreakMode.WordWrap
        };

        grid.Add(leftCol, 0, 0);
        grid.Add(label, 1, 0);
        return grid;
    }

    private static View BuildDestinationStep(string destinationName)
    {
        var grid = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(new GridLength(36)), new ColumnDefinition(GridLength.Star) },
            ColumnSpacing = 12
        };

        var pinCircle = new Border
        {
            WidthRequest = 30,
            HeightRequest = 30,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb("#EF1A1A"),
            StrokeShape = new RoundRectangle { CornerRadius = 15 },
            HorizontalOptions = LayoutOptions.Center,
            Content = new Label { Text = "📍", FontSize = 14, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };

        var destLabel = new Label
        {
            Text = $"Arrive at {destinationName}",
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#111111"),
            VerticalOptions = LayoutOptions.Center
        };

        grid.Add(pinCircle, 0, 0);
        grid.Add(destLabel, 1, 0);
        return grid;
    }
}
