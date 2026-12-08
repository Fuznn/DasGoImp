namespace DasGoImp.Views.Components;

public partial class RecommendationCardView : ContentView
{
    public RideRecommendationOption Option { get; }

    public event EventHandler<RideRecommendationOption>? CardSelected;
    public event EventHandler<RideRecommendationOption>? FareTapped;

    public RecommendationCardView(RideRecommendationOption option, bool isSelected)
    {
        InitializeComponent();
        Option = option;

        TitleLabel.Text = option.Name;
        DurationLabel.Text = option.DurationText;
        SummaryLabel.Text = option.RideSummaryText;
        FareLabel.Text = option.FormattedFare;

        if (!string.IsNullOrWhiteSpace(option.OptimizationTag))
        {
            TagBadge.IsVisible = true;
            TagLabel.Text = option.OptimizationTag;
        }

        SetSelected(isSelected);
    }

    public void SetSelected(bool isSelected)
    {
        CardBorder.Stroke = isSelected ? Color.FromArgb("#F6A000") : Colors.Transparent;
    }

    private void OnCardTapped(object? sender, TappedEventArgs e)
    {
        CardSelected?.Invoke(this, Option);
    }

    private void OnFareTapped(object? sender, TappedEventArgs e)
    {
        FareTapped?.Invoke(this, Option);
    }
}

