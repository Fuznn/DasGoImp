namespace DasGoImp.Views.Components;

public partial class MapSkeletonOverlay : ContentView
{
    public static readonly BindableProperty IsLoadingProperty = BindableProperty.Create(
        nameof(IsLoading),
        typeof(bool),
        typeof(MapSkeletonOverlay),
        false,
        propertyChanged: (bindable, _, newValue) => ((MapSkeletonOverlay)bindable).OnIsLoadingChanged((bool)newValue));

    public MapSkeletonOverlay()
    {
        InitializeComponent();
        IsVisible = false;
    }

    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    private void OnIsLoadingChanged(bool isLoading)
    {
        if (isLoading)
        {
            this.AbortAnimation("MapSkeletonFadeOut");
            IsVisible = true;
            Opacity = 1;
            ShimmerContainer.IsLoading = true;
            return;
        }

        ShimmerContainer.IsLoading = false;
        _ = FadeOutAndHideAsync();
    }

    private async Task FadeOutAndHideAsync()
    {
        if (!IsVisible)
            return;

        await this.FadeTo(0, 180, Easing.CubicOut);
        if (!IsLoading)
        {
            IsVisible = false;
            Opacity = 1;
        }
    }
}

