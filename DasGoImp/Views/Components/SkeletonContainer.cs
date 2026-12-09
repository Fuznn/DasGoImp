namespace DasGoImp.Views.Components;

/// <summary>
/// Animated pulse wrapper that reveals and fades skeleton placeholder layouts based on IsLoading.
/// </summary>
public class SkeletonContainer : ContentView
{
    private const string PulseAnimationName = "DasGoSkeletonPulse";
    private const string FadeOutAnimationName = "DasGoSkeletonFadeOut";

    public static readonly BindableProperty IsLoadingProperty = BindableProperty.Create(
        nameof(IsLoading),
        typeof(bool),
        typeof(SkeletonContainer),
        false,
        propertyChanged: (bindable, _, newValue) => ((SkeletonContainer)bindable).OnIsLoadingChanged((bool)newValue));

    public SkeletonContainer()
    {
        IsVisible = false;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        if (IsLoading)
        {
            IsVisible = true;
            Opacity = 1;
            StartPulse();
        }
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        this.AbortAnimation(PulseAnimationName);
        this.AbortAnimation(FadeOutAnimationName);
    }

    private void OnIsLoadingChanged(bool isLoading)
    {
        if (isLoading)
        {
            this.AbortAnimation(FadeOutAnimationName);
            IsVisible = true;
            Opacity = 1;
            if (IsLoaded)
                StartPulse();
            return;
        }

        _ = StopAndFadeOutAsync();
    }

    private void StartPulse()
    {
        this.AbortAnimation(PulseAnimationName);

        var pulse = new Animation();
        pulse.Add(0, 0.5, new Animation(v => Opacity = v, 1.0, 0.42, Easing.SinInOut));
        pulse.Add(0.5, 1.0, new Animation(v => Opacity = v, 0.42, 1.0, Easing.SinInOut));
        pulse.Commit(
            this,
            PulseAnimationName,
            length: 1150,
            repeat: () => IsLoading && IsLoaded);
    }

    private async Task StopAndFadeOutAsync()
    {
        this.AbortAnimation(PulseAnimationName);

        if (!IsVisible)
            return;

        await this.FadeTo(0, 160, Easing.CubicOut);
        if (!IsLoading)
        {
            IsVisible = false;
            Opacity = 1;
        }
    }
}

