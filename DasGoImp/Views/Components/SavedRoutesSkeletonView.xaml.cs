namespace DasGoImp.Views.Components;

public partial class SavedRoutesSkeletonView : ContentView
{
    public static readonly BindableProperty IsLoadingProperty = BindableProperty.Create(
        nameof(IsLoading),
        typeof(bool),
        typeof(SavedRoutesSkeletonView),
        false,
        propertyChanged: (bindable, _, newValue) =>
            ((SavedRoutesSkeletonView)bindable).ShimmerContainer.IsLoading = (bool)newValue);

    public SavedRoutesSkeletonView()
    {
        InitializeComponent();
    }

    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }
}

