namespace DasGoImp.Views.Components;

public partial class QaFeedSkeletonView : ContentView
{
    public static readonly BindableProperty IsLoadingProperty = BindableProperty.Create(
        nameof(IsLoading),
        typeof(bool),
        typeof(QaFeedSkeletonView),
        false,
        propertyChanged: (bindable, _, newValue) =>
            ((QaFeedSkeletonView)bindable).ShimmerContainer.IsLoading = (bool)newValue);

    public QaFeedSkeletonView()
    {
        InitializeComponent();
    }

    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }
}

